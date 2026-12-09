namespace BreakingNewGround.Server.Models
{
    public enum ComparisonEnum
    {
        Equal = 0,
        NotEqual = 1,
        LessThan = 2,
        LessThanOrEqual = 3,
        GreaterThan = 4,
        GreaterThanOrEqual = 5,
        TextStartsWith = 6,
        FullTextSearch = 7,
        NotContains = 8
    }
}