using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using JoiabagurPV.Domain.Enums;
using Microsoft.EntityFrameworkCore.Migrations;

namespace JoiabagurPV.Infrastructure.Data.Seeding;

/// <summary>
/// Reference data ported from <c>ai-service</c> enrichment vocabularies (closed lists + synonyms).
/// </summary>
public static partial class CatalogClassificationSeedData
{
    private static readonly DateTime SeedTimestamp = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    private static readonly (Guid Id, string Code, string DisplayName)[] PieceTypes =
    [
        (Id("pt", 1), "anillo", "Anillo"),
        (Id("pt", 2), "pendientes", "Pendientes"),
        (Id("pt", 3), "collar", "Collar"),
        (Id("pt", 4), "pulsera", "Pulsera"),
        (Id("pt", 5), "colgante", "Colgante"),
        (Id("pt", 6), "tobillera", "Tobillera"),
        (Id("pt", 7), "broche", "Broche"),
        (Id("pt", 8), "cadena", "Cadena"),
        (Id("pt", 9), "diadema", "Diadema"),
        (Id("pt", 10), "gemelos", "Gemelos"),
        (Id("pt", 11), "cinturon", "Cinturón"),
        (Id("pt", 12), "llavero", "Llavero"),
    ];

    private static readonly (string Source, string TargetCode)[] PieceTypeSynonyms =
    [
        ("sortija", "anillo"),
        ("alianza", "anillo"),
        ("gargantilla", "collar"),
        ("brazalete", "pulsera"),
        ("esclava", "pulsera"),
        ("criollas", "pendientes"),
        ("aro", "pendientes"),
        ("aros", "pendientes"),
    ];

    private static readonly string[] MaterialTerms =
    [
        "plata", "oro", "baño de oro", "hilo", "latón", "acero", "resina", "cuero", "perla",
    ];

    private static readonly (string Source, string Target)[] MaterialSynonyms =
    [
        ("plata de ley", "plata"),
        ("925", "plata"),
        ("sterling", "plata"),
        ("silver", "plata"),
        ("18k", "oro"),
        ("18kl", "oro"),
        ("18kt", "oro"),
        ("gold", "oro"),
        ("hilo encerado", "hilo"),
        ("chapado en oro", "baño de oro"),
        ("dorado", "baño de oro"),
        ("gold plated", "baño de oro"),
    ];

    private static readonly string[] StoneTerms =
    [
        "piedra", "ambar", "onix", "perla", "coral", "turquesa", "cuarzo", "amatista", "jade",
        "lapislazuli", "citrino", "granate", "malaquita", "nacar", "howlita", "aventurina",
        "obsidiana", "hematites", "ojo de tigre", "piedra luna", "labradorita", "amazonita",
        "agata", "jaspe", "madreperla", "circonita", "diamante", "zafiro", "esmeralda", "rubi",
        "topacio", "opalo", "calcedonia",
    ];

    private static readonly (string Source, string Target)[] StoneSynonyms =
    [
        ("ámbar", "ambar"),
        ("amber", "ambar"),
        ("ónix", "onix"),
        ("onyx", "onix"),
        ("nácar", "nacar"),
        ("lapis lazuli", "lapislazuli"),
        ("lapislázuli", "lapislazuli"),
        ("ágata", "agata"),
        ("agate", "agata"),
        ("ópalo", "opalo"),
        ("opal", "opalo"),
        ("rubí", "rubi"),
        ("ruby", "rubi"),
        ("zirconia", "circonita"),
        ("cz", "circonita"),
        ("moonstone", "piedra luna"),
        ("tiger eye", "ojo de tigre"),
        ("ojo-de-tigre", "ojo de tigre"),
        ("pearl", "perla"),
        ("perlas", "perla"),
    ];

    private static readonly string[] ChainTerms = ["cadena"];

    private static readonly string[] ThreadTerms = ["hilo"];

    public static void Apply(MigrationBuilder migrationBuilder)
    {
        var pieceTypeIds = PieceTypes.ToDictionary(p => p.Code, p => p.Id, StringComparer.Ordinal);

        foreach (var (id, code, displayName) in PieceTypes)
        {
            migrationBuilder.InsertData(
                "JewelryPieceTypes",
                ["Id", "Code", "DisplayName", "SortOrder", "CreatedAt", "UpdatedAt"],
                [id, code, displayName, Array.FindIndex(PieceTypes, p => p.Code == code) + 1, SeedTimestamp, SeedTimestamp]);
        }

        var pieceSynonymCounter = 1;
        foreach (var (source, targetCode) in PieceTypeSynonyms)
        {
            migrationBuilder.InsertData(
                "JewelryPieceTypeSynonyms",
                ["Id", "PieceTypeId", "SynonymText", "CreatedAt", "UpdatedAt"],
                [
                    Id("pts", pieceSynonymCounter++),
                    pieceTypeIds[targetCode],
                    Fold(source),
                    SeedTimestamp,
                    SeedTimestamp,
                ]);
        }

        var termCounter = 1;
        var vocabSynonymCounter = 1;

        var materialIds = InsertDomainTerms(migrationBuilder, CatalogVocabularyDomain.Material, MaterialTerms, ref termCounter);
        InsertDomainSynonyms(migrationBuilder, materialIds, MaterialSynonyms, ref vocabSynonymCounter);

        var stoneIds = InsertDomainTerms(migrationBuilder, CatalogVocabularyDomain.Stone, StoneTerms, ref termCounter);
        InsertDomainSynonyms(migrationBuilder, stoneIds, StoneSynonyms, ref vocabSynonymCounter);

        InsertDomainTerms(migrationBuilder, CatalogVocabularyDomain.Chain, ChainTerms, ref termCounter);

        InsertDomainTerms(migrationBuilder, CatalogVocabularyDomain.Thread, ThreadTerms, ref termCounter);
        // "hilo encerado" resolves to material hilo in the enrichment YAML; thread keeps only the canonical.
    }

    private static Dictionary<string, Guid> InsertDomainTerms(
        MigrationBuilder migrationBuilder,
        CatalogVocabularyDomain domain,
        string[] terms,
        ref int termCounter)
    {
        var ids = new Dictionary<string, Guid>(StringComparer.Ordinal);
        for (var i = 0; i < terms.Length; i++)
        {
            var canonical = terms[i];
            var id = Id("term", termCounter++);
            ids[canonical] = id;
            migrationBuilder.InsertData(
                "CatalogVocabularyTerms",
                ["Id", "Domain", "CanonicalCode", "DisplayLabel", "SortOrder", "CreatedAt", "UpdatedAt"],
                [id, (int)domain, canonical, ToDisplayLabel(canonical), i + 1, SeedTimestamp, SeedTimestamp]);
        }

        return ids;
    }

    private static void InsertDomainSynonyms(
        MigrationBuilder migrationBuilder,
        Dictionary<string, Guid> canonicalToId,
        (string Source, string Target)[] synonyms,
        ref int synonymIdCounter)
    {
        foreach (var (source, target) in synonyms)
        {
            migrationBuilder.InsertData(
                "CatalogVocabularySynonyms",
                ["Id", "TermId", "SynonymText", "CreatedAt", "UpdatedAt"],
                [
                    Id("syn", synonymIdCounter++),
                    canonicalToId[target],
                    Fold(source),
                    SeedTimestamp,
                    SeedTimestamp,
                ]);
        }
    }

    internal static string Fold(string text)
    {
        var normalized = text.Normalize(NormalizationForm.FormD);
        var stripped = new StringBuilder();
        foreach (var ch in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                stripped.Append(ch);
            }
        }

        var folded = NonAlnumRegex().Replace(stripped.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant(), " ");
        return string.Join(' ', folded.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    internal static string ToDisplayLabel(string canonical)
    {
        if (canonical.Equals("baño de oro", StringComparison.Ordinal))
        {
            return "Baño de oro";
        }

        return CultureInfo.GetCultureInfo("es-ES").TextInfo.ToTitleCase(canonical);
    }

    private static Guid Id(string prefix, int index)
    {
        var family = prefix switch
        {
            "pt" => 0x01,
            "pts" => 0x02,
            "term" => 0x03,
            "syn" => 0x04,
            _ => 0xff,
        };

        // Twelve hex digits in the trailing segment (stable, parseable Guids for migration seeds).
        var tail = (((ulong)family << 32) | (ulong)index).ToString("x12");
        return Guid.Parse($"cccc0001-0000-4000-8000-{tail}");
    }

    [GeneratedRegex(@"[^\p{L}\p{Nd}]+")]
    private static partial Regex NonAlnumRegex();
}