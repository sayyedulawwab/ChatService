using ChatService.Domain.Rooms;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatService.Infrastructure.Configurations;

internal sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("rooms");

        builder.HasKey(room => room.Id);

        builder.Property(room => room.Id)
               .HasConversion(roomId => roomId.Value, value => new RoomId(value))
               .ValueGeneratedNever();

        builder.Property(room => room.Name)
               .HasMaxLength(RoomName.MaxLength)
               .HasConversion(name => name.Value, value => RoomName.Create(value).Value);

        builder.Property(room => room.PasswordHash)
               .IsRequired(false);

        builder.Property(room => room.InviteCode)
               .HasMaxLength(Room.InviteCodeMaxLength);

        builder.HasIndex(room => room.InviteCode)
               .IsUnique();

        builder.Property(room => room.CreatedOnUtc);

        builder.Ignore(room => room.IsPrivate);

        // A membership belongs to its room: removing it from Room.Members (leaving) deletes the row,
        // and deleting a room deletes its memberships.
        builder.HasMany(room => room.Members)
               .WithOne()
               .HasForeignKey(member => member.RoomId)
               .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(room => room.Members)
               .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
