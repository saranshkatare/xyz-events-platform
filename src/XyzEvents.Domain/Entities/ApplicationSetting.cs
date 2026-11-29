using XyzEvents.Domain.Common;

namespace XyzEvents.Domain.Entities;

public class ApplicationSetting : BaseEntity
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}
