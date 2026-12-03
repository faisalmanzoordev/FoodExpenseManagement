namespace FoodExpenseManagement.API.Security
{
    public static class AuthorizationPolicies
    {
        public const string AdminOnly = "AdminOnly";
        public const string AdminOrTreasurer = "AdminOrTreasurer";
        public const string MemberOnly = "MemberOnly";
        public const string LoginRateLimit = "LoginRateLimit";
    }
}
