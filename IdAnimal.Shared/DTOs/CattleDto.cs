namespace IdAnimal.Shared.DTOs;

public class CattleDto
{
    public int Id { get; set; }
    public string? GlobalId { get; set; }
    /// <summary>Caravana electrónica (EID) que carga la app. La web no la edita:
    /// en el PUT el backend conserva la actual si viene vacía o igual.</summary>
    public string? Eid { get; set; }
    public string Caravan { get; set; } = string.Empty;
    public string? Name { get; set; }
    public decimal? Weight { get; set; }
    public string? Origin { get; set; }
    public int? Age { get; set; }
    public string? Gender { get; set; }
    public decimal? GDM { get; set; }
    public int EstablishmentId { get; set; }
    public string? EstablishmentName { get; set; }
    public int ImageCount { get; set; }
    /// <summary>Todas las fotos no excluidas, incluida la caravana (`photo_count`).
    /// Null si el backend no lo manda: usar ImageCount.</summary>
    public int? PhotoCount { get; set; }
    public int VideoCount { get; set; }
    public string? MainImageUrl { get; set; }
    public Dictionary<string, string>? CustomData { get; set; }

    // Campos extendidos para la vista de detalle (carta del animal)
    public DateTime? BirthDate { get; set; }
    public string? SanitaryHistory { get; set; }
    public int? FeedPasturePct { get; set; }
    public int? FeedFeedlotPct { get; set; }
    public int? FeedOrganicPct { get; set; }
    public int? WeightProgressPct { get; set; }
    /// <summary>CSV de identificadores de certificación, ej. "organic,brc,welfare,senasa".</summary>
    public string? Certifications { get; set; }

    // Datos de campo (los carga la app; la web también los edita). En el PUT
    // un null explícito borra: al editar hay que copiar los valores actuales.
    /// <summary>Ternero, Ternera, Novillito, Novillo, Vaquillona, Vaca o Toro.</summary>
    public string? Category { get; set; }
    /// <summary>Raza, texto libre.</summary>
    public string? Breed { get; set; }
    /// <summary>Dientes: 0, 2, 4, 6 u 8 (8 = boca llena).</summary>
    public int? Dentition { get; set; }
    /// <summary>Condición corporal de 1 (muy flaco) a 5 (muy gordo).</summary>
    public int? BodyCondition { get; set; }
    /// <summary>Preñada, Vacía o En servicio (solo hembras).</summary>
    public string? ReproductiveStatus { get; set; }
}
