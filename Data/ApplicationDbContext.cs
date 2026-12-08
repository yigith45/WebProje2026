using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<KlinikCalismaSaati> KlinikCalismaSaatleri => Set<KlinikCalismaSaati>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Uzmanlik> Uzmanliklar => Set<Uzmanlik>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<MusaitlikSaati> MusaitlikSaatleri => Set<MusaitlikSaati>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Hizmet>().Property(h => h.Ucret).HasPrecision(10, 2);
        b.Entity<Randevu>().Property(r => r.Ucret).HasPrecision(10, 2);
        b.Entity<EvcilHayvan>().Property(e => e.Kilo).HasPrecision(6, 2);
        b.Entity<Randevu>().Ignore(r => r.Bitis);

        // Veteriner <-> Hizmet ve Veteriner <-> Uzmanlik çoka-çok ilişkiler
        b.Entity<Veteriner>().HasMany(v => v.Hizmetler).WithMany(h => h.Veterinerler);
        b.Entity<Veteriner>().HasMany(v => v.Uzmanliklar).WithMany(u => u.Veterinerler);

        // Çoklu cascade yolu hatasını önlemek için randevu ilişkileri Restrict
        b.Entity<Randevu>().HasOne(r => r.Veteriner).WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasOne(r => r.Hizmet).WithMany()
            .HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasOne(r => r.EvcilHayvan).WithMany(e => e.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId).OnDelete(DeleteBehavior.Cascade);

        b.Entity<EvcilHayvan>().HasOne(e => e.Sahip).WithMany()
            .HasForeignKey(e => e.SahipId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Veteriner>().HasOne(v => v.Kullanici).WithMany()
            .HasForeignKey(v => v.KullaniciId).OnDelete(DeleteBehavior.SetNull);
    }
}
