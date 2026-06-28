using LetsConnect.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace LetsConnect.Api.Data;

public sealed class LetsConnectDbContext(DbContextOptions<LetsConnectDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<ConnectionRequest> ConnectionRequests => Set<ConnectionRequest>();
    public DbSet<UserConnection> UserConnections => Set<UserConnection>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<SessionToken> SessionTokens => Set<SessionToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.HasIndex(user => user.Username).IsUnique();
            entity.Property(user => user.Username).HasMaxLength(32);
            entity.Property(user => user.DisplayName).HasMaxLength(80);
        });

        modelBuilder.Entity<ConnectionRequest>(entity =>
        {
            entity.HasIndex(request => new { request.RequesterId, request.ReceiverId }).IsUnique();
            entity.HasOne(request => request.Requester).WithMany().HasForeignKey(request => request.RequesterId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(request => request.Receiver).WithMany().HasForeignKey(request => request.ReceiverId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<UserConnection>(entity =>
        {
            entity.HasIndex(connection => new { connection.UserAId, connection.UserBId }).IsUnique();
            entity.HasOne(connection => connection.UserA).WithMany().HasForeignKey(connection => connection.UserAId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(connection => connection.UserB).WithMany().HasForeignKey(connection => connection.UserBId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ChatMessage>(entity =>
        {
            entity.HasIndex(message => new { message.SenderId, message.ReceiverId, message.SentAt });
            entity.HasOne(message => message.Sender).WithMany().HasForeignKey(message => message.SenderId).OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(message => message.Receiver).WithMany().HasForeignKey(message => message.ReceiverId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SessionToken>(entity =>
        {
            entity.HasIndex(token => token.TokenHash).IsUnique();
            entity.HasOne(token => token.User).WithMany().HasForeignKey(token => token.UserId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
