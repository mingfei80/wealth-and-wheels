namespace WealthAndWheels.Api.Common.Interfaces;

/// <summary>
/// An entity that belongs to one household member. <c>AppDbContext</c> scopes every query
/// to the signed-in user and stamps <see cref="UserId"/> on save.
/// </summary>
public interface IUserOwned
{
    string UserId { get; set; }
}
