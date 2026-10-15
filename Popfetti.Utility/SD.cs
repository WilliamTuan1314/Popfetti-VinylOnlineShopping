namespace Popfetti.Utility
{
    public static class SD
    {
        // Role Constants (RBAC Roles)
        public const string Role_Customer = "Customer";
        public const string Role_Buyer    = "Buyer";
        public const string Role_Seller   = "Seller";
        public const string Role_Admin    = "Admin";

        // Vinyl Listing Status (MusicVinyl Status)
        public const string Status_Active   = "Active";
        public const string Status_Draft    = "Draft";
        public const string Status_Archived = "Archived";

        // Vinyl Audit Status (MusicVinyl AuditStatus)
        public const string Audit_Pending  = "Pending";
        public const string Audit_Approved = "Approved";
        public const string Audit_Rejected = "Rejected";

        // Order Status
        public const string Order_PendingPayment  = "PendingPayment";
        public const string Order_PendingShipment = "PendingShipment";
        public const string Order_Shipped         = "Shipped";
        public const string Order_Completed       = "Completed";
        public const string Order_Closed          = "Closed";

        // User Account Status (ApplicationUser Status)
        public const string User_Active   = "Active";
        public const string User_Disabled = "Disabled";

        // Strong password validation regex (length 8-20 chars, must include uppercase, lowercase, digits, special symbols, and no whitespace)
        public const string PasswordPattern = @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z\d\s])\S{8,20}$";
        public const string PasswordPatternMessage = "Password must be 8-20 characters long, include uppercase and lowercase letters, numbers, special characters, and must not contain any spaces.";
    }
}
