using System.Text.Json.Serialization;
using IdAnimal.Shared.Json;
using IdAnimal.Shared.Models;

namespace IdAnimal.Shared.DTOs;

public class CattleDetailDto
{
    public int Id { get; set; }
    public string? GlobalId { get; set; }
    /// <summary>Caravana electrónica (EID) que carga la app.</summary>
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
    /// <summary>Fotos Snout y Full no excluidas (las que sincroniza la app).</summary>
    public int ImageCount { get; set; }
    /// <summary>Todas las fotos no excluidas, incluida la caravana.</summary>
    public int? PhotoCount { get; set; }
    public int VideoCount { get; set; }
    public string? MainImageUrl { get; set; }
    public List<CattleImageDto> Images { get; set; } = new();
    public List<CattleFullImageDto> FullImages { get; set; } = new();
    public List<CattleVideoDto> Videos { get; set; } = new();
    public Dictionary<string, string>? CustomData { get; set; }

    // Campos extendidos para la vista de carta del animal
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

/// <summary>
/// Una fila de <c>imagenes_animal</c> tal como la devuelve GET /api/v1/ganado/{id}
/// (backend Python, snake_case): id, image_type, filename, image_url, added_at,
/// storage_key, excluded… La ruta servible viene en <c>image_url</c>
/// ("/static/snouts/…"), NO en <c>path</c>: <see cref="Path"/> queda por
/// compatibilidad con la API .NET vieja. Usar <see cref="Url"/>.
/// </summary>
public class CattleMediaDto
{
    public int Id { get; set; }
    public string? ImageUrl { get; set; }
    public string? ImageType { get; set; }
    public string? Filename { get; set; }
    public string? StorageKey { get; set; }

    [JsonConverter(typeof(LenientNullableDateTimeConverter))]
    public DateTime? AddedAt { get; set; }

    /// INTEGER (0/1) en la base: lo marca la revisión de entrenamiento.
    [JsonConverter(typeof(LenientBoolConverter))]
    public bool Excluded { get; set; }

    /// Legado (API .NET). El backend Python no los manda.
    public string Path { get; set; } = string.Empty;
    public DateTime AddedDate { get; set; }

    /// Ruta de la imagen, relativa al API (pasar por ApiUrl.Resolve para mostrarla).
    [JsonIgnore]
    public string? Url => !string.IsNullOrWhiteSpace(ImageUrl) ? ImageUrl
                        : !string.IsNullOrWhiteSpace(Path) ? Path
                        : null;
}

public class CattleImageDto : CattleMediaDto { }

public class CattleFullImageDto : CattleMediaDto { }

public class CattleVideoDto : CattleMediaDto { }
