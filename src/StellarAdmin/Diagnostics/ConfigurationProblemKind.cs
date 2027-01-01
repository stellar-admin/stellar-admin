namespace StellarAdmin.Diagnostics;

// The kind of a configuration problem. Its value is the problem's log event ID, so values never change.
internal enum ConfigurationProblemKind
{
    // The resource's options could not be built
    ResourceFailed = 1000,

    InvalidSlug = 1001,
    SlugInUse = 1002,
    ResourceSlugRepeated = 1003,
    BlankLabel = 1004,

    InvalidPageSizes = 1010,
    InvalidDefaultPageSize = 1011,
    InvalidScope = 1012,
    RepeatedScope = 1013,
    UnknownDefaultScope = 1014,
    UnsortableDefaultSort = 1015,
    NestedFrozenColumn = 1016,

    CreateWithoutHandler = 1020,
    EditWithoutHandler = 1021,
    ViewWithoutFields = 1022,
    ViewWithoutHandler = 1023,
    DeleteWithoutHandler = 1024,

    InlineRowsWithoutKey = 1030,

    // 1031 retired (InlineCreateMissingRequired)
    InlineRowFieldWithoutColumn = 1032,
    UnknownKeptField = 1033,
    UnknownParentField = 1034,
    DependencyCycle = 1035,
    InlineRowsWithoutForm = 1036,

    ImageFieldWithoutStore = 1040,
    InvalidUploadLimits = 1041,
    EmptyIconList = 1042,
    InlineIconsWithoutList = 1043,
    UnknownIcons = 1044,
    FieldWithoutSetter = 1045,
    MismatchedBadgeText = 1046,
    ValueWithoutText = 1047,
    ComputedColumnWithoutTitle = 1048,
    ComputedColumnSortedByName = 1049,
    RepeatedSortName = 1050,
    ComputedFieldWithoutTitle = 1051,
    MismatchedHandler = 1052,
    ColumnDisplayWithHandler = 1053,
    InvalidSelector = 1054,
    InvalidValue = 1055,
    StaleModelBuilder = 1056,

    UnsuitableEditor = 1057,
    TemplateMismatch = 1058,
    LookupCreateUnavailable = 1059,

    RowDetailsWithoutPanels = 1060,
    RowDetailPanelWithoutName = 1061,
    RepeatedRowDetailPanel = 1062,
    RowDetailsWithoutKey = 1063,

    ReferenceUnavailable = 1064,
    ReferenceFilterIgnored = 1065,
    InferredEditorUnavailable = 1066,
    RowLinkUnavailable = 1067,
    LabelCannotBeHidden = 1068,

    WordmarkWithSubtitle = 1070,
    InvalidLink = 1071,

    // Reported by an integration through ResourceOptions.ReportProblem, with its own event ID. StellarAdmin's EF Core
    // integration uses 1080 to 1089.
    Integration = 1079,

    // Logged by StellarAdmin.UI's icon options
    SkippedIconMapping = 1090,

    BlankWidgetName = 1100,
    RepeatedWidgetName = 1101,
    BlankWidgetPartial = 1102,
    UnusableWidgetHandler = 1103,
    MismatchedWidgetParameters = 1104,
    IgnoredWidgetSetting = 1105,

    SeparatorWithSeparateItems = 1110,

    TooManyCardStats = 1120,
    CardDisplayWithHandler = 1121,
    CardOverlayWithoutImage = 1122,
    UntitledHandlerCards = 1123,

    InvalidActionName = 1130,
    RepeatedActionName = 1131,
    RecordActionWithoutKey = 1132,
    ActionVisibilityWithoutViewHandler = 1133,
    ActionFormWithoutFields = 1134,
}
