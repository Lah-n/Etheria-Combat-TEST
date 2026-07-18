using EtheriaCombat.Models;

namespace EtheriaCombat.Simulation;

public sealed record FightResult(
    Fighter? Winner,
    Fighter? Loser,
    int TicksElapsed,
    IReadOnlyList<string> Log
);

public sealed class LeaderboardEntry
{
    public int Rank { get; set; }
    public string FighterName { get; set; } = "";
    public string WeaponName { get; set; } = "";
    public Rarity Rarity { get; set; }
    public int VigorLevel { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    public int TotalCurrencyEarned { get; set; }

    public int TotalFights => Wins + Losses;
    public double WinRate => TotalFights == 0 ? 0 : (double)Wins / TotalFights;
}

public sealed record Leaderboard(
    IReadOnlyList<LeaderboardEntry> Rankings,
    IReadOnlyList<FightResult> AllResults
);
