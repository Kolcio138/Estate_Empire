namespace EstateEmpire.Core
{
    /// <summary>Secret codes typed into the in-game console. For testing.</summary>
    public static class Cheats
    {
        public const int BigMoney = 100000, BigReputation = 30;

        /// <summary>Runs a code and returns what to tell the player.</summary>
        public static string Run(string code, Tenancy tenancy)
        {
            switch ((code ?? "").Trim().ToLowerInvariant())
            {
                case "bigmoney":
                    tenancy.TrySpend(-BigMoney); // a negative amount adds money
                    return "Cheat: +" + BigMoney;
                case "bigrep":
                    tenancy.ChangeReputation(BigReputation);
                    return "Cheat: reputation +" + BigReputation;
                default:
                    return "Unknown code";
            }
        }
    }
}
