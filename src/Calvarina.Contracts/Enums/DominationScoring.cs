using System.Text.Json.Serialization;

namespace Calvarina.Contracts.Enums;

[JsonConverter(typeof(JsonStringEnumConverter<DominationScoring>))]
public enum DominationScoring
{
    /// <summary>Un punto per ogni secondo di possesso.</summary>
    Linear,
    /// <summary>Punti della striscia continua = secondi_continui * 2^x, con x che cresce ogni N secondi.</summary>
    Exponential
}
