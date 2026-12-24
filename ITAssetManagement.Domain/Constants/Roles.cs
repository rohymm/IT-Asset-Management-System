namespace ITAssetManagement.Domain.Constants
{
    // Role names used everywhere in the project (one place, no typos)
    public static class Roles
    {
        public const string Employee = "Employee";
        public const string ITSupport = "ITSupport";
        public const string ITSupervisor = "ITSupervisor";
        public const string Administrator = "Administrator";

        public static readonly string[] All =
        {
            Employee, ITSupport, ITSupervisor, Administrator
        };
    }
}