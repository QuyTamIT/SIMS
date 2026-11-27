using SIMS.Application.Dashboards;

namespace SIMS.Web.Models.Accounts;

public sealed record AccountProfileViewModel(ProfileData? Profile = null, ProfileState? State = null);
