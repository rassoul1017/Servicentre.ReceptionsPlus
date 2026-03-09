using Microsoft.EntityFrameworkCore;

namespace Servicentre.ReceptionsPlus.App.Database;

public partial class ReceptionContext : DbContext {
    public ReceptionContext() {}

    public ReceptionContext(DbContextOptions<ReceptionContext> options): base(options) {}

    public virtual DbSet<InventoryMovement> InventoryMovements { get; set; }

    public virtual DbSet<InventoryMovementDetail> InventoryMovementDetails { get; set; }

    public virtual DbSet<MovementAction> MovementActions { get; set; }

    public virtual DbSet<MovementReferenceType> MovementReferenceTypes { get; set; }

    public virtual DbSet<UserSession> UserSessions { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder) {
        if (!optionsBuilder.IsConfigured) {
            // Just to enable compiling the DbContext.
            optionsBuilder.UseSqlServer(string.Empty);
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder) {
        modelBuilder.Entity<InventoryMovement>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Inventor__3214EC07C3351EED");

            entity.ToTable("InventoryMovement");

            entity.Property(e => e.EndTime).HasColumnType("datetime");
            entity.Property(e => e.StartTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Time).HasDefaultValue(new TimeOnly(0, 0, 0));

            entity.HasOne(d => d.Session).WithMany(p => p.InventoryMovements)
                .HasForeignKey(d => d.SessionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserSession_InventoryMovement");
        });

        modelBuilder.Entity<InventoryMovementDetail>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Inventor__3214EC07D0DAF0AE");

            entity.ToTable("InventoryMovementDetail");

            entity.Property(e => e.Destination)
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.Origin)
                .HasMaxLength(150)
                .IsUnicode(false);
            entity.Property(e => e.ProductDescription).HasMaxLength(90);
            entity.Property(e => e.ProductNumber).HasMaxLength(20);
            entity.Property(e => e.Qty).HasColumnType("decimal(10, 4)");
            entity.Property(e => e.ReferenceNo).HasMaxLength(100);
            entity.Property(e => e.SupplierProductNumber).HasMaxLength(20);

            entity.HasOne(d => d.Action).WithMany(p => p.InventoryMovementDetails)
                .HasForeignKey(d => d.ActionId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_MovementAction");

            entity.HasOne(d => d.Movement).WithMany(p => p.InventoryMovementDetails)
                .HasForeignKey(d => d.MovementId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_InventoryMovement");

            entity.HasOne(d => d.ReferenceType).WithMany(p => p.InventoryMovementDetails)
                .HasForeignKey(d => d.ReferenceTypeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_MovementReferenceType");
        });

        modelBuilder.Entity<MovementAction>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Movement__3214EC07E03ADDCB");

            entity.ToTable("MovementAction");

            entity.Property(e => e.Description).IsUnicode(false);
            entity.Property(e => e.Name).HasMaxLength(150);
        });

        modelBuilder.Entity<MovementReferenceType>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Movement__3214EC07DE78DE82");

            entity.ToTable("MovementReferenceType");

            entity.Property(e => e.Description).HasMaxLength(150);
            entity.Property(e => e.Name).HasMaxLength(150);
        });

        modelBuilder.Entity<UserSession>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__UserSess__3214EC076394ED7F");

            entity.ToTable("UserSession");

            entity.Property(e => e.Date)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.EndTime).HasColumnType("datetime");
            entity.Property(e => e.StartTime)
                .HasDefaultValueSql("(getdate())")
                .HasColumnType("datetime");
            entity.Property(e => e.Username).HasMaxLength(150);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
