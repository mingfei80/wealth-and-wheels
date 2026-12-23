namespace WealthAndWheels.Api.Common.Interfaces;

/// <summary>The signed-in user for the current request.</summary>
public interface ICurrentUser
{
    /// <summary>The user's id, or <c>null</c> when nobody is signed in.</summary>
    string? UserId { get; }
}
