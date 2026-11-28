using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatService.Infrastructure.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");

        builder.HasKey(user => user.Id);

        builder.Property(user => user.Id)
               .HasConversion(userId => userId.Value, value => new UserId(value))
               .ValueGeneratedNever();

        builder.Property(user => user.Name)
               .HasMaxLength(UserName.MaxLength)
               .HasConversion(name => name.Value, value => UserName.Create(value).Value);

        builder.Property(user => user.Email)
               .HasMaxLength(Domain.Users.Email.MaxLength)
               .HasConversion(email => email.Value, value => Domain.Users.Email.Create(value).Value);

        builder.HasIndex(user => user.Email)
               .IsUnique();

        builder.Property(user => user.PasswordHash);
        builder.Property(user => user.CreatedOnUtc);
    }
}
