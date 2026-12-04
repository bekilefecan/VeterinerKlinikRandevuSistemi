namespace VeterinerKlinikRandevuSistemi.Models
{
    // Rol isimleri tek yerde dursun diye sabit olarak tutulur.
    // Kullanım: [Authorize(Roles = Roller.Admin)]
    public static class Roller
    {
        public const string Admin = "Admin";
        public const string Veteriner = "Veteriner";
        public const string Uye = "Uye";

        public static readonly string[] Hepsi = { Admin, Veteriner, Uye };
    }
}
