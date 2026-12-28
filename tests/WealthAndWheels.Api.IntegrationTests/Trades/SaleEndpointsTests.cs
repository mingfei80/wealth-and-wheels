using System.Net;
using System.Net.Http.Json;
using WealthAndWheels.Api.Common.Pagination;
using WealthAndWheels.Api.Features.Trades.ApproveSales;
using WealthAndWheels.Api.Features.Trades.GetSales;
using WealthAndWheels.Api.Features.Trades.GetSaleYears;
using WealthAndWheels.Api.Features.Trades.GetSecurities;
using WealthAndWheels.Api.Features.Trades.Holdings;

namespace WealthAndWheels.Api.IntegrationTests.Trades;

/// <summary>Each test uses its own account and its own year, because the data isn't reset between tests.</summary>
public sealed class SaleEndpointsTests(TradesApiFixture api) : IClassFixture<TradesApiFixture>
{
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Approve_StoresTheSale_OldestFirst()
    {
        var (accountId, securityId) = await BuyAsync("S1", 2001);
        await SellAsync(accountId, securityId, "2001-03-01", 4, 500);
        await SellAsync(accountId, securityId, "2001-04-01", 6, 540);
        var sales = await SalesAsync(accountId);
        sales.Select(sale => (sale.ProfitGbp, sale.Status)).ShouldBe([(100, SaleStatus.Suggested), (-60, SaleStatus.Suggested)]);

        await ShouldFailAsync(await ApproveAsync(sales[1]), "older sales");
        (await ApproveAsync(sales[0])).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ApproveAsync(sales[1])).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await SalesAsync(accountId)).ShouldAllBe(sale => sale.Status == SaleStatus.Approved && sale.ApprovedProfitGbp == sale.ProfitGbp);
        await ShouldFailAsync(await DeleteAsync($"transactions/{sales[0].TransactionId}"), "Undo the approval first");
        (await PostAsync("sales/undo-approval", KeyOf(sales[0]))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await DeleteAsync($"transactions/{sales[0].TransactionId}")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ApprovedSale_NeedsAReview_WhenAnEarlierBuyIsAdded()
    {
        var (accountId, securityId) = await BuyAsync("S2", 2002);
        await SellAsync(accountId, securityId, "2002-03-01", 5, 600);
        await ApproveAsync((await SalesAsync(accountId)).Single());

        await AddAsync(new { accountId, securityId, type = "Buy", tradeDate = "2002-02-01", quantity = 10, amountGbp = 2000 });

        var sale = (await SalesAsync(accountId)).Single();
        (sale.Status, sale.ProfitGbp, sale.ApprovedProfitGbp).ShouldBe((SaleStatus.NeedsReview, -150, 100));
        (await ApproveAsync(sale)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SalesAsync(accountId)).Single().Status.ShouldBe(SaleStatus.Approved);
    }

    [Fact]
    public async Task ApproveAll_LeavesOutSalesWithAWarning_AndTheYearCannotBeLocked()
    {
        var (accountId, securityId) = await BuyAsync("S3", 2003);
        await SellAsync(accountId, securityId, "2003-03-01", 5, 600);
        await SellAsync(accountId, securityId, "2003-04-01", 50, 600);

        var response = await PostAsync("sales/approve-all", new { year = 2003 });

        var result = (await response.Content.ReadFromJsonAsync<ApproveSalesResponse>(CancellationToken))!;
        (result.ApprovedCount, result.SkippedCount).ShouldBe((1, 1));
        await ShouldFailAsync(await PostAsync("sales/years/2003/lock"), "Approve every sale first");
    }

    [Fact]
    public async Task LockedYear_KeepsItsApprovals_UntilItIsUnlocked()
    {
        var (accountId, securityId) = await BuyAsync("S4", 2004);
        await SellAsync(accountId, securityId, "2004-03-01", 5, 600);
        await PostAsync("sales/approve-all", new { year = 2004 });
        (await PostAsync("sales/years/2004/lock")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var sale = (await SalesAsync(accountId)).Single();

        await ShouldFailAsync(await PostAsync("sales/years/2004/lock"), "already locked");
        await ShouldFailAsync(await PostAsync("sales/undo-approval", KeyOf(sale)), "2004 is locked");
        await SellAsync(accountId, securityId, "2004-02-01", 1, 90);
        await ShouldFailAsync(await ApproveAsync((await SalesAsync(accountId))[0]), "2004 is locked");
        var year = await YearAsync(2004);
        (year.IsLocked, year.SaleCount, year.ApprovedCount, year.ProfitGbp).ShouldBe((true, 2, 1, 100));

        (await DeleteAsync("sales/years/2004/lock")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await PostAsync("sales/undo-approval", KeyOf(sale))).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task LockedYear_KeepsItsTotal_WhenALateBuyChangesTheCost()
    {
        var (accountId, securityId) = await BuyAsync("S8", 2007);
        await SellAsync(accountId, securityId, "2007-03-01", 5, 600);
        await PostAsync("sales/approve-all", new { year = 2007 });
        (await PostAsync("sales/years/2007/lock")).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        await AddAsync(new { accountId, securityId, type = "Buy", tradeDate = "2007-02-01", quantity = 10, amountGbp = 2000 });

        var year = await YearAsync(2007);
        (year.ProfitGbp, year.NeedsReviewCount).ShouldBe((100, 1));
        (await DeleteAsync("sales/years/2007/lock")).EnsureSuccessStatusCode();
        (await YearAsync(2007)).ProfitGbp.ShouldBe(-150);
    }

    /// <summary>In the last year of this class, because the payment also stops later years.</summary>
    [Fact]
    public async Task Lock_Waits_ForTheEventOfAPayment()
    {
        var (accountId, securityId) = await BuyAsync("S9", 2020);
        await SellAsync(accountId, securityId, "2020-03-01", 5, 600);
        await AddAsync(new { accountId, securityId, type = "CompanyPayment", tradeDate = "2020-06-01", amountGbp = 700 });
        await PostAsync("sales/approve-all", new { year = 2020 });

        await ShouldFailAsync(await PostAsync("sales/years/2020/lock"), "Add the company event for the Company S9 payment first");
    }

    [Fact]
    public async Task Approve_Waits_ForTheSalesOfTheOldCompany_AfterAMerger()
    {
        var (accountId, securityId) = await BuyAsync("S10", 2008);
        var newId = (await BuyAsync("S11", 2008)).SecurityId;
        await SellAsync(accountId, securityId, "2008-02-01", 5, 600);
        (await PostAsync("company-events", new
        {
            type = "Merger", securityId, newSecurityId = newId, effectiveDate = "2008-04-01", sharesBefore = 1, sharesAfter = 1,
        })).EnsureSuccessStatusCode();
        await SellAsync(accountId, newId, "2008-05-01", 5, 700);
        var sales = await SalesAsync(accountId);

        await ShouldFailAsync(await ApproveAsync(sales[1]), "older sales");
        (await ApproveAsync(sales[0])).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ApproveAsync(sales[1])).StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task WriteOff_IsApprovedPerAccount_AndItsEventCannotBeDeletedThen()
    {
        var (accountId, securityId) = await BuyAsync("S5", 2005);
        var otherId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T9", "S6");
        await AddAsync(new { accountId = otherId, securityId, type = "Buy", tradeDate = "2005-01-03", quantity = 1, amountGbp = 70 });
        (await PostAsync("company-events", new { type = "WriteOff", securityId, effectiveDate = "2005-06-01" })).EnsureSuccessStatusCode();
        var sale = (await SalesAsync(accountId)).Single();
        sale.ProfitGbp.ShouldBe(-1000);

        (await ApproveAsync(sale)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await SalesAsync(otherId)).Single().Status.ShouldBe(SaleStatus.Suggested);
        (await ApproveAsync((await SalesAsync(otherId)).Single())).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await ShouldFailAsync(await DeleteAsync($"company-events/{sale.CompanyEventId}"), "Undo the approval first");

        // Selling the shares before the write-off leaves nothing to write off, but the approval stays visible.
        await SellAsync(otherId, securityId, "2005-02-01", 1, 60);
        var gone = (await SalesAsync(otherId)).Single(item => item.CompanyEventId is not null);
        (gone.Status, gone.Quantity, gone.HasWarning).ShouldBe((SaleStatus.NeedsReview, 0, true));
    }

    [Fact]
    public async Task AnotherUser_CannotSeeApproveOrLock()
    {
        var (accountId, securityId) = await BuyAsync("S7", 2006);
        await SellAsync(accountId, securityId, "2006-03-01", 5, 600);
        var key = KeyOf((await SalesAsync(accountId)).Single());

        (await PostAsync("sales/approve", key, api.Robin)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        await PostAsync("sales/approve", key);
        (await PostAsync("sales/undo-approval", key, api.Robin)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await PostAsync("sales/years/2006/lock", client: api.Robin)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await PostAsync("sales/years/2006/lock")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await DeleteAsync("sales/years/2006/lock", api.Robin)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await api.Robin.GetFromJsonAsync<PagedList<SaleResponse>>("/api/trades/sales", CancellationToken))!.TotalCount.ShouldBe(0);
    }

    /// <summary>A new account that bought 10 shares of a new company for £1,000 on 2 January.</summary>
    private async Task<(Guid AccountId, Guid SecurityId)> BuyAsync(string accountCode, int year)
    {
        var accountId = await TradesApiFixture.GetOrAddAccountAsync(api.Alex, "T9", accountCode);
        var response = await PostAsync("securities", new { name = $"Company {accountCode}", quoteCurrency = "GBP" });
        var securityId = (await response.Content.ReadFromJsonAsync<SecurityResponse>(CancellationToken))!.Id;
        await AddAsync(new { accountId, securityId, type = "Buy", tradeDate = $"{year}-01-02", quantity = 10, amountGbp = 1000 });
        return (accountId, securityId);
    }

    private Task SellAsync(Guid accountId, Guid securityId, string tradeDate, int quantity, int amountGbp) =>
        AddAsync(new { accountId, securityId, type = "Sell", tradeDate, quantity, amountGbp });

    private async Task AddAsync(object transaction) => (await PostAsync("transactions", transaction)).EnsureSuccessStatusCode();

    private async Task<IReadOnlyList<SaleResponse>> SalesAsync(Guid accountId) =>
        (await api.Alex.GetFromJsonAsync<PagedList<SaleResponse>>($"/api/trades/sales?accountId={accountId}", CancellationToken))!.Items;

    private async Task<SaleYearResponse> YearAsync(int year) =>
        (await api.Alex.GetFromJsonAsync<PagedList<SaleYearResponse>>("/api/trades/sales/years?pageSize=100", CancellationToken))!
            .Items.Single(item => item.Year == year);

    private static object KeyOf(SaleResponse sale) => new { sale.AccountId, sale.TransactionId, sale.CompanyEventId };

    private Task<HttpResponseMessage> ApproveAsync(SaleResponse sale) => PostAsync("sales/approve", KeyOf(sale));

    private Task<HttpResponseMessage> PostAsync(string path, object? body = null, HttpClient? client = null) =>
        (client ?? api.Alex).PostAsJsonAsync($"/api/trades/{path}", body ?? new { }, CancellationToken);

    private Task<HttpResponseMessage> DeleteAsync(string path, HttpClient? client = null) =>
        (client ?? api.Alex).DeleteAsync(new Uri($"/api/trades/{path}", UriKind.Relative), CancellationToken);

    private static async Task ShouldFailAsync(HttpResponseMessage response, string message)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(CancellationToken)).ShouldContain(message);
    }
}
