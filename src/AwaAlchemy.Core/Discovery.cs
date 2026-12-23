namespace AwaAlchemy.Core;

public enum DiscoveryKind : byte
{
    Recipe,
    Material,
}

/// <summary>A newly unlocked recipe or element, queued for the UI toast + palette refresh.</summary>
public sealed record DiscoveryEvent(
    DiscoveryKind Kind,
    string RecipeId,
    string Title,
    string Formula,
    string Detail,
    string Glyph,
    string ColorHex,
    Material? Material);
