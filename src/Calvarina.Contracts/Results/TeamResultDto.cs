namespace Calvarina.Contracts.Results;

public class TeamResultDto
{
    public int TeamId { get; set; }
    public string Name { get; set; } = "";
    public string Color { get; set; } = "";
    public double Score { get; set; }
    public int Deaths { get; set; }
    public int Captures { get; set; }
    public int Players { get; set; }
}
