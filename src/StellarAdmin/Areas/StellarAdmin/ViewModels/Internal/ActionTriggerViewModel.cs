namespace StellarAdmin.Areas.StellarAdmin.ViewModels.Internal;

internal enum ActionTriggerMode
{
    HeaderButton,
    RowIconButton,
    MenuItem,
}

internal sealed class ActionTriggerViewModel(ResourceActionViewModel action, ActionTriggerMode mode)
{
    public ResourceActionViewModel Action { get; } = action;

    public ActionTriggerMode Mode { get; } = mode;
}
