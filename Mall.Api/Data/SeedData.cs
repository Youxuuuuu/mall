using Mall.Api.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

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
        var environment = services.GetRequiredService<IHostEnvironment>();
        var catalogProducts = CreateProducts().ToArray();

        if (environment.IsDevelopment() || environment.IsEnvironment("Testing"))
        {
            await SyncCatalogAsync(dbContext, catalogProducts);
        }
        else if (!await dbContext.Products.AnyAsync())
        {
            dbContext.Products.AddRange(catalogProducts);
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

    private static async Task SyncCatalogAsync(MallDbContext dbContext, IReadOnlyCollection<Product> catalogProducts)
    {
        var existingProducts = await dbContext.Products
            .OrderBy(x => x.Name)
            .ToListAsync();

        if (IsLegacyCatalog(existingProducts))
        {
            dbContext.Carts.RemoveRange(dbContext.Carts);
        }

        var incomingById = catalogProducts.ToDictionary(x => x.Id);

        foreach (var existing in existingProducts)
        {
            if (!incomingById.TryGetValue(existing.Id, out var incoming))
            {
                dbContext.Products.Remove(existing);
                continue;
            }

            existing.Name = incoming.Name;
            existing.Category = incoming.Category;
            existing.Description = incoming.Description;
            existing.Price = incoming.Price;
            existing.Stock = incoming.Stock;
            existing.ImageUrl = incoming.ImageUrl;
            existing.IsFeatured = incoming.IsFeatured;
        }

        var existingIds = existingProducts.Select(x => x.Id).ToHashSet();
        dbContext.Products.AddRange(catalogProducts.Where(x => !existingIds.Contains(x.Id)));

        await dbContext.SaveChangesAsync();
    }

    private static readonly string[] LegacyCatalogNameKeywords =
    [
        "键盘",
        "耳机",
        "台灯",
        "工学椅",
        "扩展坞",
        "显示器支架",
        "鼠标",
        "保温杯"
    ];

    private static readonly string[] LegacyCatalogImagePaths =
    [
        "/images/keyboard.svg",
        "/images/headset.svg",
        "/images/lamp.svg",
        "/images/chair.svg",
        "/images/dock.svg",
        "/images/stand.svg",
        "/images/mouse.svg",
        "/images/cup.svg"
    ];

    private static bool IsLegacyCatalog(IEnumerable<Product> existingProducts)
    {
        return existingProducts.Any(product =>
            LegacyCatalogNameKeywords.Any(keyword => product.Name.Contains(keyword, StringComparison.OrdinalIgnoreCase)) ||
            LegacyCatalogImagePaths.Contains(product.ImageUrl, StringComparer.OrdinalIgnoreCase));
    }

    private static IEnumerable<Product> CreateProducts()
    {
        return
        [
            new Product { Id = Guid.Parse("82d56468-9321-4638-b8e9-a6d70d2def11"), Name = "3-6岁晚安启蒙绘本礼盒", Category = "绘本阅读", Description = "包含 6 册睡前主题绘本，适合亲子共读和日常情绪表达启蒙。", Price = 169m, Stock = 28, ImageUrl = "/images/products/storybook-bedtime-box.png", IsFeatured = true },
            new Product { Id = Guid.Parse("ddbff406-dd9c-429f-868a-390204f29381"), Name = "1-3岁感统软积木套装", Category = "启蒙玩具", Description = "柔软安全的抓握积木，帮助低龄孩子建立颜色识别与手眼协调。", Price = 239m, Stock = 20, ImageUrl = "https://images.pexels.com/photos/6990406/pexels-photo-6990406.jpeg?auto=compress&cs=tinysrgb&h=750&w=1260", IsFeatured = true },
            new Product { Id = Guid.Parse("de574266-2d62-432c-b994-bb78f877b40a"), Name = "儿童泡沫洗发沐浴二合一", Category = "洗护护理", Description = "温和无泪配方，适合 3-12 岁孩子日常清洁，按压即出细腻泡沫。", Price = 89m, Stock = 36, ImageUrl = "/images/products/kids-shampoo-bodywash.png", IsFeatured = false },
            new Product { Id = Guid.Parse("bdfb8d73-806c-4d6a-b164-5fcfac26b355"), Name = "6-12岁轻量护脊书包", Category = "学习出行", Description = "分区收纳与减负背负结合，适合小学阶段上学和兴趣班往返。", Price = 299m, Stock = 14, ImageUrl = "/images/products/kids-backpack-ergonomic.png", IsFeatured = true },
            new Product { Id = Guid.Parse("3e98bc5d-3ec1-4c68-a44f-ac61363d2f68"), Name = "儿童分格餐盘餐具礼盒", Category = "喂养用品", Description = "适合自主进食训练，分格设计让主食、蔬果和点心更好分区。", Price = 129m, Stock = 32, ImageUrl = "/images/products/kids-section-plate-set.png", IsFeatured = false },
            new Product { Id = Guid.Parse("c2fe575f-3fb0-4c98-a995-1c7afd1cd71f"), Name = "4-8岁拼图认知成长盒", Category = "启蒙玩具", Description = "动物、交通与自然主题拼图卡片，帮助孩子提升专注力与图形认知。", Price = 149m, Stock = 24, ImageUrl = "/images/products/kids-puzzle-learning-box.png", IsFeatured = false },
            new Product { Id = Guid.Parse("994cd8a8-b4ce-4d5b-98d3-dd0d75541d66"), Name = "儿童防漏吸管保温水壶", Category = "学习出行", Description = "一键弹盖加吸管设计，适合幼儿园到小学阶段随身饮水。", Price = 119m, Stock = 40, ImageUrl = "/images/products/kids-straw-bottle.png", IsFeatured = true },
            new Product { Id = Guid.Parse("d0a4cd0a-2977-4f25-bf84-b95cb6ef67b7"), Name = "安抚陪伴小熊抱枕玩偶", Category = "睡眠陪伴", Description = "柔软亲肤材质，适合午睡、入园适应期与夜间安抚陪伴。", Price = 139m, Stock = 22, ImageUrl = "/images/products/teddy-pillow-doll.png", IsFeatured = true },

            new Product { Id = Guid.Parse("a1b8d0f1-1ad2-4b47-bd68-301efef71101"), Name = "4-8岁认知翻翻书套装", Category = "绘本阅读", Description = "通过翻页互动认识颜色、职业和交通工具，适合学前阅读启蒙。", Price = 118m, Stock = 26, ImageUrl = "https://images.pexels.com/photos/2801567/pexels-photo-2801567.jpeg?auto=compress&cs=tinysrgb&h=750&w=1260", IsFeatured = false },
            new Product { Id = Guid.Parse("a1b8d0f1-1ad2-4b47-bd68-301efef71102"), Name = "6-10岁桥梁阅读故事书", Category = "绘本阅读", Description = "从图文共读过渡到章节阅读，帮助孩子建立独立阅读兴趣。", Price = 136m, Stock = 18, ImageUrl = "https://images.pexels.com/photos/3457273/pexels-photo-3457273.jpeg?auto=compress&cs=tinysrgb&h=750&w=1260", IsFeatured = false },
            new Product { Id = Guid.Parse("a1b8d0f1-1ad2-4b47-bd68-301efef71103"), Name = "8-12岁科学探索图书盒", Category = "绘本阅读", Description = "围绕太空、人体和自然现象设计的科普阅读组合，适合课外拓展。", Price = 188m, Stock = 16, ImageUrl = "https://images.pexels.com/photos/3661366/pexels-photo-3661366.jpeg?auto=compress&cs=tinysrgb&h=750&w=1260", IsFeatured = true },

            new Product { Id = Guid.Parse("b2c9e1a2-2be3-4c58-ae79-412ff0f82204"), Name = "2-4岁磁吸拼搭积木盒", Category = "启蒙玩具", Description = "利用磁吸形状组合房屋和动物，适合亲子一起搭建基础结构。", Price = 219m, Stock = 19, ImageUrl = "https://images.pexels.com/photos/6692949/pexels-photo-6692949.jpeg?auto=compress&cs=tinysrgb&h=750&w=1260", IsFeatured = true },
            new Product { Id = Guid.Parse("b2c9e1a2-2be3-4c58-ae79-412ff0f82205"), Name = "5-8岁创意拼插轨道玩具", Category = "启蒙玩具", Description = "用不同轨道和零件搭建滚珠路线，锻炼空间想象力和耐心。", Price = 259m, Stock = 13, ImageUrl = "/images/products/track-building-toy.png", IsFeatured = false },

            new Product { Id = Guid.Parse("c3daf2b3-3cf4-4d69-bf8a-523001093306"), Name = "婴童桃叶舒缓润肤乳", Category = "洗护护理", Description = "清爽不黏腻的日常保湿乳，适合洗澡后护理和换季期使用。", Price = 96m, Stock = 34, ImageUrl = "/images/products/kids-moisturizing-lotion.png", IsFeatured = false },
            new Product { Id = Guid.Parse("c3daf2b3-3cf4-4d69-bf8a-523001093307"), Name = "儿童软毛护龈牙刷套装", Category = "洗护护理", Description = "软毛刷头和防滑握柄设计，帮助孩子逐步建立刷牙习惯。", Price = 59m, Stock = 48, ImageUrl = "/images/products/kids-toothbrush-set.png", IsFeatured = false },
            new Product { Id = Guid.Parse("c3daf2b3-3cf4-4d69-bf8a-523001093308"), Name = "儿童洗护旅行收纳包", Category = "洗护护理", Description = "可收纳牙刷、沐浴小瓶和梳子，适合外出过夜或假期旅行。", Price = 79m, Stock = 21, ImageUrl = "/images/products/kids-toiletry-travel-bag.png", IsFeatured = true },

            new Product { Id = Guid.Parse("d4eb03c4-4d05-4e7a-80ab-6341121a4409"), Name = "幼儿园轻便卡通双肩包", Category = "学习出行", Description = "轻量包体加卡通造型，适合 2-5 岁孩子短途出行和入园使用。", Price = 158m, Stock = 25, ImageUrl = "/images/products/kindergarten-cartoon-backpack.png", IsFeatured = false },
            new Product { Id = Guid.Parse("d4eb03c4-4d05-4e7a-80ab-6341121a4410"), Name = "1-6年级大容量补习袋", Category = "学习出行", Description = "适合装绘本、作业本和练习册，周末补课和兴趣班通勤更方便。", Price = 88m, Stock = 39, ImageUrl = "/images/products/kids-study-tote-bag.png", IsFeatured = false },

            new Product { Id = Guid.Parse("e5fc14d5-5e16-4f8b-91bc-7452232b5511"), Name = "316不锈钢保温饭盒", Category = "喂养用品", Description = "分层保温设计，适合带饭、带粥和学校午餐使用。", Price = 149m, Stock = 23, ImageUrl = "/images/products/stainless-lunch-box.png", IsFeatured = true },
            new Product { Id = Guid.Parse("e5fc14d5-5e16-4f8b-91bc-7452232b5512"), Name = "宝宝硅胶围兜辅食碗组", Category = "喂养用品", Description = "包含围兜、吸盘碗和辅食勺，适合添加辅食和自主进食练习。", Price = 109m, Stock = 31, ImageUrl = "/images/products/baby-bib-bowl-set.png", IsFeatured = false },
            new Product { Id = Guid.Parse("e5fc14d5-5e16-4f8b-91bc-7452232b5513"), Name = "儿童点心便当盒三件套", Category = "喂养用品", Description = "给水果、点心和小份主食分装更整齐，适合上学和出游携带。", Price = 99m, Stock = 42, ImageUrl = "/images/products/kids-snack-lunch-box-set.png", IsFeatured = false },

            new Product { Id = Guid.Parse("f60d25e6-6f27-409c-a2cd-8563343c6614"), Name = "云朵绒安睡抱抱熊", Category = "睡眠陪伴", Description = "蓬松绒面与柔和配色更适合 bedtime routine，给孩子稳定的陪伴感。", Price = 168m, Stock = 17, ImageUrl = "/images/products/sleepy-bear-plush.png", IsFeatured = false },
            new Product { Id = Guid.Parse("f60d25e6-6f27-409c-a2cd-8563343c6615"), Name = "午睡陪伴兔兔玩偶", Category = "睡眠陪伴", Description = "适合幼儿园午睡和居家安抚，柔软抱感让孩子更容易入睡。", Price = 128m, Stock = 20, ImageUrl = "/images/products/bunny-nap-plush.png", IsFeatured = false },
            new Product { Id = Guid.Parse("f60d25e6-6f27-409c-a2cd-8563343c6616"), Name = "床边安抚布偶礼盒", Category = "睡眠陪伴", Description = "适合作为生日或入园礼物，夜间抱着入睡更有安全感。", Price = 189m, Stock = 15, ImageUrl = "/images/products/bedside-comfort-doll-box.png", IsFeatured = true }
        ];
    }
}


