using Mall.Api.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Mall.Api.Data;

public static class SeedData
{
    public const string DemoPassword = "MallDemo123";

    private static readonly (string UserName, string Email)[] DemoUsers =
    [
        ("Ada", "ada@mall.local"),
        ("Linus", "linus@mall.local"),
        ("Grace", "grace@mall.local")
    ];

    public static async Task InitializeAsync(IServiceProvider services)
    {
        var dbContext = services.GetRequiredService<MallDbContext>();
        var userManager = services.GetRequiredService<UserManager<AppUser>>();

        if (!await dbContext.Products.AnyAsync())
        {
            dbContext.Products.AddRange(CreateProducts());
            await dbContext.SaveChangesAsync();
        }

        foreach (var (userName, email) in DemoUsers)
        {
            var existingUser = await userManager.FindByEmailAsync(email);
            if (existingUser is not null)
            {
                continue;
            }

            var user = new AppUser
            {
                UserName = userName,
                Email = email,
                EmailConfirmed = true
            };

            var result = await userManager.CreateAsync(user, DemoPassword);
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(x => x.Description));
                throw new InvalidOperationException($"Failed to seed demo user {email}: {errors}");
            }
        }
    }

    private static IEnumerable<Product> CreateProducts()
    {
        return
        [
            new Product { Id = Guid.Parse("82d56468-9321-4638-b8e9-a6d70d2def11"), Name = "AeroDesk Pro 键盘", Category = "键盘", Description = "87 键机械键盘，静音线性轴，适合办公与夜间创作。", Price = 599m, Stock = 18, ImageUrl = "/images/keyboard.svg", IsFeatured = true },
            new Product { Id = Guid.Parse("ddbff406-dd9c-429f-868a-390204f29381"), Name = "NovaSound 头戴耳机", Category = "音频", Description = "包耳式无线耳机，支持降噪与长续航，适合沉浸式工作。", Price = 899m, Stock = 12, ImageUrl = "/images/headset.svg", IsFeatured = true },
            new Product { Id = Guid.Parse("de574266-2d62-432c-b994-bb78f877b40a"), Name = "Halo Beam 台灯", Category = "桌面", Description = "极简桌面灯，三档色温，柔和漫反射光源。", Price = 299m, Stock = 24, ImageUrl = "/images/lamp.svg", IsFeatured = false },
            new Product { Id = Guid.Parse("bdfb8d73-806c-4d6a-b164-5fcfac26b355"), Name = "CloudMesh 人体工学椅", Category = "家具", Description = "高弹网布靠背与可调腰托，长时间久坐更舒适。", Price = 1699m, Stock = 6, ImageUrl = "/images/chair.svg", IsFeatured = true },
            new Product { Id = Guid.Parse("3e98bc5d-3ec1-4c68-a44f-ac61363d2f68"), Name = "Orbit USB-C 扩展坞", Category = "配件", Description = "轻量铝合金扩展坞，支持 HDMI、网口与 PD 快充。", Price = 459m, Stock = 20, ImageUrl = "/images/dock.svg", IsFeatured = false },
            new Product { Id = Guid.Parse("c2fe575f-3fb0-4c98-a995-1c7afd1cd71f"), Name = "PaperFlow 显示器支架", Category = "桌面", Description = "胡桃木纹理显示器支架，帮助整理桌面线材。", Price = 239m, Stock = 15, ImageUrl = "/images/stand.svg", IsFeatured = false },
            new Product { Id = Guid.Parse("994cd8a8-b4ce-4d5b-98d3-dd0d75541d66"), Name = "PixelPad 无线鼠标", Category = "配件", Description = "低延迟静音鼠标，支持蓝牙与 2.4G 双连接。", Price = 199m, Stock = 30, ImageUrl = "/images/mouse.svg", IsFeatured = false },
            new Product { Id = Guid.Parse("d0a4cd0a-2977-4f25-bf84-b95cb6ef67b7"), Name = "CalmCup 保温杯", Category = "生活", Description = "316 不锈钢内胆，适合通勤与工位日常使用。", Price = 149m, Stock = 40, ImageUrl = "/images/cup.svg", IsFeatured = false }
        ];
    }
}
