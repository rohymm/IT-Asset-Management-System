namespace ITAssetManagement.Domain.Constants
{
    // Role names used everywhere in the project (one place, no typos)
    public static class Roles
    {
        public const string Employee = "Employee";
        public const string ITSupport = "ITSupport";
        public const string ITSupervisor = "ITSupervisor";
        public const string Administrator = "Administrator";

        // Roles allowed to work with assets (all IT staff)
        public const string Staff = ITSupport + "," + ITSupervisor + "," + Administrator;

        // Roles allowed to do the sensitive actions
        public const string Managers = ITSupervisor + "," + Administrator;

        public static readonly string[] All =
        {
            Employee, ITSupport, ITSupervisor, Administrator
        };
    }
}