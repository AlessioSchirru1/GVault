using GestionnaireAPI.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Reflection.Emit;

namespace GestionnaireAPI.Data;

public class AppDbContext : DbContext
{

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users { get; set; }
    public DbSet<Password> Passwords { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("gestionnaire");
        modelBuilder.Entity<User>().ToTable("users");
        modelBuilder.Entity<Password>().ToTable("passwords");

        modelBuilder.Entity<User>().Property(u => u.Id).HasColumnName("id");
        modelBuilder.Entity<User>().Property(u => u.Email).HasColumnName("email");
        modelBuilder.Entity<User>().Property(u => u.MasterPassword).HasColumnName("master_password");
        modelBuilder.Entity<User>().Property(u => u.CreatedAt).HasColumnName("created_at");

        modelBuilder.Entity<Password>().Property(p => p.Id).HasColumnName("id");
        modelBuilder.Entity<Password>().Property(p => p.UserId).HasColumnName("user_id");
        modelBuilder.Entity<Password>().Property(p => p.SiteName).HasColumnName("site_name");
        modelBuilder.Entity<Password>().Property(p => p.Login).HasColumnName("login");
        modelBuilder.Entity<Password>().Property(p => p.PasswordEncrypted).HasColumnName("password_encrypted");
        modelBuilder.Entity<Password>().Property(p => p.CreatedAt).HasColumnName("created_at");
    }
}