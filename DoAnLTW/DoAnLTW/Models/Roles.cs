namespace DoAnLTW.Models;

public static class Roles
{
    public const string Admin = "Quản trị viên";
    public const string Staff = "Nhân viên bán hàng";
    public const string Customer = "Khách hàng";
    public const string LegacySeller = "Người bán";
    public const string BackOffice = Admin + "," + Staff;
}

