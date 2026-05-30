namespace SpiritValeAutoFarmBot
{
    /// <summary>
    /// Stub ใน Payload — ถ้า code ถึงจุดนี้ได้ แสดงว่า Loader ตรวจ license ผ่านแล้ว
    /// IsLicensed คืน true เสมอ, LastFailureReason ว่าง
    /// </summary>
    public static class LicenseValidator
    {
        public static bool   IsLicensed        => true;
        public static string LastFailureReason => "";
    }
}
