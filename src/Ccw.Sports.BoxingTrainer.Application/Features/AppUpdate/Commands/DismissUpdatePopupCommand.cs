using Ccw.Sports.BoxingTrainer.Domain.Features.AppUpdate;

namespace Ccw.Sports.BoxingTrainer.Application.Features.AppUpdate.Commands;

/// <summary>Records that the user dismissed the "new version" pop-up for <paramref name="Version"/> (the latest version at that time), so it is not shown again until a newer one is released. The Update badge is not affected.</summary>
public sealed record DismissUpdatePopupCommand(AppVersion Version);
