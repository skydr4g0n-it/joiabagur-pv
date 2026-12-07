namespace JoiabagurPV.Application.Configuration;

/// <summary>Rule-based catalog classification (replaces LLM enrich when enabled).</summary>
public class CatalogClassificationOptions
{
    public const string SectionName = "CatalogClassification";

    /// <summary>When true, rule-based classification is active and the AI enrich gateway is not registered.</summary>
    public bool Enabled { get; set; } = true;
}