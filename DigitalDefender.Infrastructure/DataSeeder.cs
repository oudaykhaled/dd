using Infrastructure.Context;
using DigitalDefender.Infrastructure.Core;
using DigitalDefender.Infrastructure.Models;

namespace DigitalDefender.Infrastructure
{
    public class DataSeeder
    {
        public static async Task Seed(DigitalDefenderDBContext context, string storagePath)
        {
            DBIndex dBIndex = new DBIndex();

            if (!context.Activities.Any())
            {
                await dBIndex.CreateIndex<Activity>(context.Database, x => x.Link);
                await dBIndex.CreateIndex<Activity>(context.Database, x => x.PostLink);
                await dBIndex.CreateIndex<Activity>(context.Database, x => x.Type);
                await dBIndex.CreateIndex<Activity>(context.Database, x => x.IsDeleted);
                await dBIndex.CreateIndex<Activity>(context.Database, x => x.SocialType);
                await dBIndex.CreateIndex<Activity>(context.Database, x => x.CreatedOn);
                await dBIndex.CreateIndex<Activity>(context.Database, x => x.ModifiedOn);
                await dBIndex.CreateIndex<Activity>(context.Database, x => x.UserGuid);
                await dBIndex.CreateIndex<Activity>(context.Database, x => x.PostGuid);
                await dBIndex.CreateIndex<Activity>(context.Database, x => x.ActivityGuid);
            }

            if (!context.Roles.Any())
            {
                await dBIndex.CreateIndex<Role>(context.Database, x => x.Tag);
                await dBIndex.CreateIndex<Role>(context.Database, x => x.Name);
                await dBIndex.CreateIndex<Role>(context.Database, x => x.Level);
                await dBIndex.CreateIndex<Role>(context.Database, x => x.IsDeleted);

                List<Role> roles = new List<Role>();
                Role role = new Role();
                role.Name = "Super Admin";
                role.Tag = "SUPER_ADMIN";
                role.CreatedOn = DateTime.UtcNow;
                role.Level = 9999;
                role.Type = (int)RoleType.System;
                roles.Add(role);

                role = new Role();
                role.Name = "Admin";
                role.Tag = "ADMIN";
                role.Type = (int)RoleType.System;
                role.CreatedOn = DateTime.UtcNow;
                role.Level = 999;
                roles.Add(role);

                role = new Role();
                role.Name = "Guest";
                role.Tag = "GUEST";
                role.CreatedOn = DateTime.UtcNow;
                role.Level = 1;
                roles.Add(role);

                role = new Role();
                role.Name = "Member";
                role.Tag = "MEMBER";
                role.CreatedOn = DateTime.UtcNow;
                role.Level = 2;
                roles.Add(role);

                context.RoleCollection.InsertMany(roles);
            }

            if (!context.Users.Any())
            {
                await dBIndex.CreateIndex<User>(context.Database, x => x.FirstName);
                await dBIndex.CreateIndex<User>(context.Database, x => x.LastName);
                await dBIndex.CreateIndex<User>(context.Database, x => x.Email);
                await dBIndex.CreateIndex<User>(context.Database, x => x.IsActive);
                await dBIndex.CreateIndex<User>(context.Database, x => x.IsDeleted);
                await dBIndex.CreateIndex<User>(context.Database, x => x.CreatedOn);
                await dBIndex.CreateIndex<User>(context.Database, x => x.ModifiedOn);
                await dBIndex.CreateIndex<User>(context.Database, x => x.UserGuid);
                await dBIndex.CreateIndex<User>(context.Database, x => x.Device);
                await dBIndex.CreateIndex<User>(context.Database, x => x.Role);

                List<User> users = new List<User>();
                User user = new User();
                user.FirstName = "Super";
                user.LastName = "Admin";
                user.Email = "superadmin@digitaldefender.com";
                user.Password = "1000:TnceqSaPhME8zeaixT8ri/bKl7tDaCZs:y190XVVgjk2HSg26FrUVc5xi35XJwURc";
                user.IsActive = true;
                user.UserGuid = Guid.NewGuid();
                user.CreatedOn = DateTime.UtcNow;
                user.Role = SystemRoles.SUPERADMIN;

                users.Add(user);

                user = new User();
                user.FirstName = "Admin";
                user.LastName = "";
                user.Email = "admin@digitaldefender.com";
                user.Password = "1000:Qs9Rg8PZ5N3Ul/Jxr/2jHPSJSzdPcUqP:/oNj0z5enUFak8jb9vLu+sFyyirRs/Cn";
                user.IsActive = true;
                user.UserGuid = Guid.NewGuid();
                user.CreatedOn = DateTime.UtcNow;
                user.Role = SystemRoles.ADMIN;

                users.Add(user);

                context.UserCollection.InsertMany(users);
            }


            if (!context.Posts.Any())
            {
                await dBIndex.CreateIndex<Post>(context.Database, x => x.IsDeleted);
                await dBIndex.CreateIndex<Post>(context.Database, x => x.PostGuid);
                await dBIndex.CreateIndex<Post>(context.Database, x => x.CreatedOn);
                await dBIndex.CreateIndex<Post>(context.Database, x => x.PublishedOn);
                await dBIndex.CreateIndex<Post>(context.Database, x => x.UnpublishedOn);
                await dBIndex.CreateIndex<Post>(context.Database, x => x.SocialType);
                await dBIndex.CreateIndex<Post>(context.Database, x => x.Type);
                await dBIndex.CreateIndex<Post>(context.Database, x => x.Comments);
                await dBIndex.CreateIndex<Post>(context.Database, x => x.IsActive);
                await dBIndex.CreateIndex<Post>(context.Database, x => x.StatusID);
                await dBIndex.CreateIndex<Post>(context.Database, x => x.Link);
                await dBIndex.CreateIndex<Post>(context.Database, x => x.OriginalLink);
                await dBIndex.CreateIndex<Post>(context.Database, x => x.UserGuid);
                await dBIndex.CreateIndex<Post>(context.Database, x => x.Attachment);

                await dBIndex.CreateIndex<Media>(context.Database, x => x.IsDeleted);
                await dBIndex.CreateIndex<Media>(context.Database, x => x.MediaGuid);
                await dBIndex.CreateIndex<Media>(context.Database, x => x.Name);
                await dBIndex.CreateIndex<Media>(context.Database, x => x.Extension);
                await dBIndex.CreateIndex<Media>(context.Database, x => x.CreatedOn);
                await dBIndex.CreateIndex<Media>(context.Database, x => x.MediaType);
                await dBIndex.CreateIndex<Media>(context.Database, x => x.RelativeUrl);
                await dBIndex.CreateIndex<Media>(context.Database, x => x.Day);
                await dBIndex.CreateIndex<Media>(context.Database, x => x.Month);
                await dBIndex.CreateIndex<Media>(context.Database, x => x.Year);
                await dBIndex.CreateIndex<Media>(context.Database, x => x.Size);

                List<Media> medias = new List<Media>();
                Media media = new Media();
                media.CreatedOn = DateTime.UtcNow;
                media.MediaGuid = Guid.Parse("11cfc5b3-8b6a-4561-92a8-07ad1faf3f09");
                media.MediaType = MediaType.Video;
                media.Name = "11cfc5b3-8b6a-4561-92a8-07ad1faf3f09.mp4";
                media.Extension = ".mp4";
                media.Size = 2230000;
                media.Year = 2024;
                media.Month = 4;
                media.Day = 18;
                media.RelativeUrl = "\\Video\\2024\\4\\18";
                medias.Add(media);

                context.MediaCollection.InsertMany(medias);

                List<Post> posts = new List<Post>();
                Post post = new Post();
                post.CreatedOn = DateTime.UtcNow;
                post.PostGuid = Guid.NewGuid();
                post.SocialType = (int)SocialType.Facebook;
                post.Link = "https://www.facebook.com/ilmioviaggioanewyork/videos/8065697900110937/";
                post.Comments = new List<string>() { "Oggi la mamma di Martina ci cucina qualcosa" };
                post.Type = (int)PostType.Reply;
                post.IsActive = true;
                post.StatusID = (int)PostStatus.APPROVED;
                posts.Add(post);

                post = new Post();
                post.CreatedOn = DateTime.UtcNow;
                post.PostGuid = Guid.NewGuid();
                post.SocialType = (int)SocialType.Twitter;
                post.Link = "https://twitter.com/Cristiano/status/1775605279603794276?ref_src=twsrc%5Etfw";
                post.Comments = new List<string>() { "IT'S ON! 💥 \r\n@erakulis_app\r\n is a project very close to my heart. Born from my desire to promote a balanced and healthy lifestyle for everyone. Now, the tools to care for your body and mind are right at your fingertips!" };
                post.Type = (int)PostType.Reply;
                post.IsActive = true;
                post.StatusID = (int)PostStatus.APPROVED;
                posts.Add(post);

                post = new Post();
                post.CreatedOn = DateTime.UtcNow;
                post.PostGuid = Guid.NewGuid();
                post.SocialType = (int)SocialType.Instagram;
                post.Attachment = "11cfc5b3-8b6a-4561-92a8-07ad1faf3f09";
                post.Comments = new List<string>() { "Heaviest rainfall in Dubai" };
                post.Type = (int)PostType.Post;
                post.Link = "https://www.instagram.com/reel/C52h6DjJpQp";
                post.IsActive = true;
                post.StatusID = (int)PostStatus.APPROVED;
                posts.Add(post);

                post = new Post();
                post.CreatedOn = DateTime.UtcNow;
                post.PostGuid = Guid.NewGuid();
                post.SocialType = (int)SocialType.Instagram;
                post.Link = "https://www.instagram.com/reel/C5gG6EeuRHp";
                post.Comments = new List<string>() { "Eclissi solare a New York" };
                post.Type = (int)PostType.Report;
                post.IsActive = true;
                post.StatusID = (int)PostStatus.APPROVED;
                posts.Add(post);

                post = new Post();
                post.CreatedOn = DateTime.UtcNow;
                post.PostGuid = Guid.NewGuid();
                post.SocialType = (int)SocialType.TikTok;
                post.Link = "https://www.tiktok.com/@cristiano_ronldo.cr7/video/7344044333416615214";
                post.Comments = new List<string>() { "Cristiano Ronaldo" };
                post.Type = (int)PostType.Report;
                post.IsActive = true;
                post.StatusID = (int)PostStatus.APPROVED;
                posts.Add(post);

                post = new Post();
                post.CreatedOn = DateTime.UtcNow;
                post.PostGuid = Guid.NewGuid();
                post.SocialType = (int)SocialType.TikTok;
                post.Link = "https://www.tiktok.com/@messi.18642/video/7338731283612241160";
                post.Comments = new List<string>() { "Messi #ChampionsLeague #MessiGoat" };
                post.Type = (int)PostType.Report;
                post.IsActive = true;
                post.StatusID = (int)PostStatus.APPROVED;
                posts.Add(post);

                post = new Post();
                post.CreatedOn = DateTime.UtcNow;
                post.PostGuid = Guid.NewGuid();
                post.SocialType = (int)SocialType.TikTok;
                post.Link = "https://www.tiktok.com/@euro2024/video/7320284446224076064";
                post.Comments = new List<string>() { "Bellingham #Euro2024" };
                post.Type = (int)PostType.Report;
                post.IsActive = true;
                post.StatusID = (int)PostStatus.APPROVED;
                posts.Add(post);

                context.PostCollection.InsertMany(posts);
            }
        }
    }
}
