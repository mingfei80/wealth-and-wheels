using System.Net;
using System.Net.Http.Json;
using WealthAndWheels.Api.Features.Expenses.Entities;
using WealthAndWheels.Api.Features.Expenses.GetPayments;

namespace WealthAndWheels.Api.IntegrationTests.Expenses;

/// <summary>Each test uses its own shop name, because the data isn't reset between tests.</summary>
public sealed class UpdatePaymentTests(ExpensesApiFixture api) : IClassFixture<ExpensesApiFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task AChoiceByHand_IsKept_UntilThePaymentGoesBackToTheRules()
    {
        var (payment, categoryId) = await AddPaymentAsync("ALPHA");
        await SaveAsync(new { isSetByHand = true, type = "Spending", categoryId, shopName = " Mine ", note = " Paid back " });
        await SaveRuleAsync("ALPHA", "Rule name");
        (await GetAsync("ALPHA")).ShouldBe(
            payment with { ShopName = "Mine", CategoryId = categoryId, CategoryName = "ALPHA", Note = "Paid back", IsSetByHand = true });

        await SaveAsync(new { isSetByHand = true, type = "Moved", shopName = " ", note = "Paid back" });
        (await GetAsync("paid BACK")).ShouldBe(payment with { Type = PaymentType.Moved, Note = "Paid back", IsSetByHand = true });

        // The other values are ignored, and the rule that is saved later sorts it again.
        await SaveAsync(new { isSetByHand = false, type = "Moved", shopName = "Mine", categoryId, note = "Only a note" });
        (await GetAsync("ALPHA")).ShouldBe(payment with { ShopName = "Rule name", Type = PaymentType.Betting, Note = "Only a note" });
        await SaveRuleAsync("ALPHA 1", "New name");
        (await GetAsync("ALPHA")).ShouldBe(payment with { ShopName = "New name", Type = PaymentType.Betting, Note = "Only a note" });

        await SaveAsync(new { isSetByHand = false, note = " " });
        (await GetAsync("ALPHA")).Note.ShouldBeNull();

        async Task SaveAsync(object request) => (await PutAsync(payment.Id, request)).ShouldBe(HttpStatusCode.NoContent);
        async Task SaveRuleAsync(string matchText, string shopName) =>
            (await api.Alex.PutAsJsonAsync("/api/expenses/shop-rules", new { matchText, type = "Betting", shopName }, CancellationToken))
                .EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Update_ChangesNothing_WhenAValueIsWrong_OrForAnotherUser()
    {
        var (payment, categoryId) = await AddPaymentAsync("BRAVO");
        foreach (var request in new object[]
        {
            new { isSetByHand = true, type = "Spending" }, new { isSetByHand = true, type = "Moved", categoryId },
            new { isSetByHand = true, type = 9 }, new { isSetByHand = true, type = "Moved", shopName = new string('x', 101) },
            new { isSetByHand = false, note = new string('x', 501) },
        })
        {
            (await PutAsync(payment.Id, request)).ShouldBe(HttpStatusCode.BadRequest, $"{request}");
        }

        var moved = new { isSetByHand = true, type = "Moved" };
        (await PutAsync(payment.Id, new { isSetByHand = true, type = "Spending", categoryId = Guid.NewGuid() })).ShouldBe(HttpStatusCode.NotFound);
        (await PutAsync(Guid.NewGuid(), moved)).ShouldBe(HttpStatusCode.NotFound);
        (await PutAsync(payment.Id, moved, api.Robin)).ShouldBe(HttpStatusCode.NotFound);
        (await GetAsync("BRAVO")).ShouldBe(payment);
    }

    /// <summary>Adds a payment to sort, and a category with the same name.</summary>
    private async Task<(PaymentResponse Payment, Guid CategoryId)> AddPaymentAsync(string name)
    {
        var accountId = await ExpensesApiFixture.AddAccountAsync(api.Alex, name, null);
        var category = new Category { Name = name };
        await using var dbContext = await api.OpenDatabaseAsync();
        dbContext.Add(new CategoryGroup { Name = name, Categories = [category] });
        dbContext.Add(new Payment { SpendingAccountId = accountId, PaymentDate = new DateOnly(2025, 1, 2), Description = $"{name} 1", AmountGbp = 5m });
        await dbContext.SaveChangesAsync(CancellationToken);
        return (await GetAsync(name), category.Id);
    }

    private async Task<PaymentResponse> GetAsync(string search) =>
        (await api.Alex.GetFromJsonAsync<PaymentPageResponse>($"/api/expenses/payments?search={search}", CancellationToken))!.Payments.Items.Single();

    private async Task<HttpStatusCode> PutAsync(Guid id, object request, HttpClient? client = null) =>
        (await (client ?? api.Alex).PutAsJsonAsync($"/api/expenses/payments/{id}", request, CancellationToken)).StatusCode;
}
