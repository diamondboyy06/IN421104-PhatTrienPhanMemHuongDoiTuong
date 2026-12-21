using EduHub.Application.Clubs;
using EduHub.Domain.Abstractions;
using EduHub.Domain.Entities;
using Moq;

namespace EduHub.Tests.Clubs;

public class ClubServiceTests
{
    [Fact]
    public async Task SearchAsync_ClampsPageSizeAndMapsDtos()
    {
        // Arrange
        var clubs = new Mock<IClubRepository>();
        var uow = new Mock<IUnitOfWork>();
        var sample = new List<Club> { Club.Create("CLB Lập trình", "Thuật toán") };
        clubs.Setup(r => r.SearchAsync("lập", 0, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync((sample, 1));
        var service = new ClubService(clubs.Object, uow.Object);

        // Act
        var result = await service.SearchAsync(new SearchClubsQuery("lập", Page: -2, PageSize: 500));

        // Assert
        Assert.Equal(1, result.Page);
        Assert.Equal(100, result.PageSize);
        Assert.Equal(1, result.TotalCount);
        Assert.Single(result.Items);
        Assert.Equal("CLB Lập trình", result.Items[0].Name);
    }
}
