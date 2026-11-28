using ChatService.Domain.Rooms;
using ChatService.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ChatService.Infrastructure.Configurations;

internal sealed class MemberConfiguration : IEntityTypeConfiguration<Member>
{
    public void Configure(EntityTypeBuilder<Member> builder)
    {
        builder.ToTable("members");

        builder.HasKey(member => member.Id);

        // The id is made in the domain, so a new member found in Room.Members is an insert, not an update.
        builder.Property(member => member.Id)
               .HasConversion(memberId => memberId.Value, value => new MemberId(value))
               .ValueGeneratedNever();

        builder.Property(member => member.UserId)
               .HasConversion(userId => userId.Value, value => new UserId(value));

        builder.Property(member => member.RoomId)
               .HasConversion(roomId => roomId.Value, value => new RoomId(value));

        builder.Property(member => member.Role);
        builder.Property(member => member.JoinedOnUtc);

        // One membership per user and room; a concurrent second join fails here.
        builder.HasIndex(member => new { member.UserId, member.RoomId })
               .IsUnique();

        builder.HasOne<User>()
               .WithMany()
               .HasForeignKey(member => member.UserId)
               .OnDelete(DeleteBehavior.Cascade);
    }
}
