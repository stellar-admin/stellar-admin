using AdminPlayground.Data;

namespace AdminPlayground.Resources.AncillariesSettings;

public sealed class AncillariesSettingForm
{
    public List<string> Domains { get; set; } = [];

    public AncillariesSetting Setting { get; set; } = new();
}
