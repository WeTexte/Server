using System;
using System.Collections.Generic;

namespace WeText.Database;

public static class TestDataSeeder
{
    // PROMPT DONNER A L'IA:
    /**
        Tu es un développeur senior C# / .NET 10. Génère une classe statique `TestDataSeeder` en C# (namespace `WeText.Database`) qui remplit une base de données SQLite via l'API de repositories `WeTextDb` ci-dessous.

        ### Contexte du projet (WeText)
        WeText est un serveur de messagerie décentralisé. Les salons (`Channel`) sans tags sont publics. Les salons ayant un ou plusieurs tags sont accessibles uniquement aux utilisateurs (`User`) possédant au moins un tag en commun. Les utilisateurs bannis (`IsBanned == true`) n'ont accès à aucun salon.

        ### Signatures disponibles sur `WeTextDb`
        - `db.Tags.Create(string name)` -> retourne `Tag` (avec `.Id`, `.Name`)
        - `db.Channels.Create(string name)` -> retourne `Channel` (avec `.Id`, `.Name`). Note : le channel ID `1` ('General') existe déjà en base.
        - `db.Channels.AddTag(int channelId, int tagId)` -> associe un tag à un salon
        - `db.Users.UpsertFromJwt(string uuid, string userName, string? pseudo, string? profilePicturePath)` -> retourne `User` (avec `.Uuid`)
        - `db.Users.AddTag(string userUuid, int tagId)` -> associe un tag à un utilisateur
        - `user.Ban()` suivi de `db.Users.Save(User user)` -> bannit un utilisateur
        - `db.Messages.Create(int channelId, string userUuid, string content)` -> insère un message et calcule automatiquement `ChannelMessageId`

        ### Contraintes pour le jeu de données à générer
        1. Crée 5 tags réalistes (ex: `Admin`, `Moderator`, `Dev`, `Ops`, `BetaTester`).
        2. Crée 5 nouveaux salons en plus du salon existant ID `1` ('General') : 2 salons publics (sans tags) et 3 salons restreints avec des combinaisons de tags différentes.
        3. Crée 10 utilisateurs avec des UUID valides au format standard (`xxxxxxxx-xxxx-xxxx-xxxx-xxxxxxxxxxxx`), des pseudos variés, certains sans pseudo (`null`), et des chemins d'avatar (`/uploads/avatars/<uuid>.png` ou `null`).
        4. Assigne des tags variés aux utilisateurs de manière à couvrir tous les cas de figure :
          - Un administrateur ayant accès à tous les salons.
          - Des utilisateurs ayant accès uniquement à certains salons restreints.
          - Un nouvel utilisateur sans aucun tag (accès uniquement aux salons publics).
          - Au moins 1 utilisateur banni (`user.Ban()` + `db.Users.Save(user)`).
        5. Génère des conversations crédibles et réalistes en anglais :
          - Au moins 65 messages dans le salon `1` ('General') pour permettre de tester la pagination par lots de 50 messages.
          - Entre 10 et 20 messages cohérents dans chacun des autres salons, postés uniquement par des utilisateurs ayant effectivement accès à ces salons.
        6. La méthode publique doit être `public static void Seed(WeTextDb db)`. N'utilise aucune requête SQL brute, passe uniquement par `db`. Retourne uniquement le code C# complet prêt à compiler, sans texte superflus.
    */
    public static void Seed(WeTextDb db)
    {
        ArgumentNullException.ThrowIfNull(db);

        // 1. Create 5 realistic tags
        var tagAdmin = db.Tags.Create("Admin");
        var tagModerator = db.Tags.Create("Moderator");
        var tagDev = db.Tags.Create("Dev");
        var tagOps = db.Tags.Create("Ops");
        var tagBetaTester = db.Tags.Create("BetaTester");

        // 2. Channels: ID 1 ('General') already exists and is public (no tags).
        // Create 2 additional public channels (no tags) and 3 restricted channels.
        const int generalChannelId = 1;
        var randomChannel = db.Channels.Create("random");
        var announcementsChannel = db.Channels.Create("announcements");

        var staffLoungeChannel = db.Channels.Create("staff-lounge");
        db.Channels.AddTag(staffLoungeChannel.Id, tagAdmin.Id);
        db.Channels.AddTag(staffLoungeChannel.Id, tagModerator.Id);

        var engineeringChannel = db.Channels.Create("engineering");
        db.Channels.AddTag(engineeringChannel.Id, tagDev.Id);
        db.Channels.AddTag(engineeringChannel.Id, tagOps.Id);

        var betaFeedbackChannel = db.Channels.Create("beta-feedback");
        db.Channels.AddTag(betaFeedbackChannel.Id, tagDev.Id);
        db.Channels.AddTag(betaFeedbackChannel.Id, tagBetaTester.Id);
        
        // dev user
        var dev = db.Users.UpsertFromJwt(
            "61121a97-cc3e-4899-968b-17d9704f947c",
            "dev",
            "DEV (test user)",
            "/uploads/avatars/61121a97-cc3e-4899-968b-17d9704f947c.png");

        // 3. Create 10 users with standard UUIDs, varied pseudos (including null), and avatar paths
        var alice = db.Users.UpsertFromJwt(
            "8f14e45f-ea9a-4b1c-9d2e-3f4a5b6c7d8e",
            "alice.vance",
            "Alice (Root)",
            "/uploads/avatars/8f14e45f-ea9a-4b1c-9d2e-3f4a5b6c7d8e.png");

        var marcus = db.Users.UpsertFromJwt(
            "c9f0f895-fb98-4b2c-8d3e-4f5a6b7c8d9e",
            "marcus.cole",
            "Marcus",
            "/uploads/avatars/c9f0f895-fb98-4b2c-8d3e-4f5a6b7c8d9e.png");

        var elena = db.Users.UpsertFromJwt(
            "45c48cce-2e2d-4f3a-9b4c-5d6e7f8a9b0c",
            "elena.rostova",
            "Elena R.",
            "/uploads/avatars/45c48cce-2e2d-4f3a-9b4c-5d6e7f8a9b0c.png");

        var devon = db.Users.UpsertFromJwt(
            "d3d94468-02a4-4259-855d-6e7f8a9b0c1d",
            "devon.brooks",
            null,
            "/uploads/avatars/d3d94468-02a4-4259-855d-6e7f8a9b0c1d.png");

        var kenji = db.Users.UpsertFromJwt(
            "6512bd43-d9ca-46e0-9c72-7f8a9b0c1d2e",
            "kenji.takahashi",
            "Kenji",
            null);

        var sophia = db.Users.UpsertFromJwt(
            "c20ad4d7-6fe9-4759-aa27-8a9b0c1d2e3f",
            "sophia.chen",
            "Soph",
            "/uploads/avatars/c20ad4d7-6fe9-4759-aa27-8a9b0c1d2e3f.png");

        var liam = db.Users.UpsertFromJwt(
            "c51ce410-c124-410e-8db5-9b0c1d2e3f4a",
            "liam.oconnor",
            "Liam_O",
            null);

        var nina = db.Users.UpsertFromJwt(
            "aab32389-22bc-425a-9f60-0c1d2e3f4a5b",
            "nina.patel",
            null,
            "/uploads/avatars/aab32389-22bc-425a-9f60-0c1d2e3f4a5b.png");

        var lucas = db.Users.UpsertFromJwt(
            "9bf31c7f-f062-436a-976d-1d2e3f4a5b6c",
            "lucas.meyer",
            "Lucas (Newbie)",
            null);

        var bannedUser = db.Users.UpsertFromJwt(
            "c74d97b0-1eae-457e-86cc-2e3f4a5b6c7d",
            "troll.account99",
            null,
            null);

        // 4. Assign tags to cover all permission scenarios
        // Admin with access to all channels
        db.Users.AddTag(alice.Uuid, tagAdmin.Id);
        db.Users.AddTag(alice.Uuid, tagModerator.Id);
        db.Users.AddTag(alice.Uuid, tagDev.Id);
        db.Users.AddTag(alice.Uuid, tagOps.Id);
        db.Users.AddTag(alice.Uuid, tagBetaTester.Id);
        
        // dev user
        db.Users.AddTag(dev.Uuid, tagAdmin.Id);
        db.Users.AddTag(dev.Uuid, tagModerator.Id);
        db.Users.AddTag(dev.Uuid, tagDev.Id);
        db.Users.AddTag(dev.Uuid, tagOps.Id);
        db.Users.AddTag(dev.Uuid, tagBetaTester.Id);

        // Partial restricted access users
        db.Users.AddTag(marcus.Uuid, tagModerator.Id); // staff-lounge only

        db.Users.AddTag(elena.Uuid, tagDev.Id); // engineering + beta-feedback

        db.Users.AddTag(devon.Uuid, tagOps.Id); // engineering only

        db.Users.AddTag(kenji.Uuid, tagDev.Id); // staff-lounge + engineering + beta-feedback
        db.Users.AddTag(kenji.Uuid, tagModerator.Id);

        db.Users.AddTag(sophia.Uuid, tagBetaTester.Id); // beta-feedback only

        db.Users.AddTag(liam.Uuid, tagOps.Id); // engineering + beta-feedback
        db.Users.AddTag(liam.Uuid, tagBetaTester.Id);

        db.Users.AddTag(nina.Uuid, tagBetaTester.Id); // beta-feedback only

        // lucas intentionally receives no tags (public channels only)

        // Banned user (revokes access to all channels)
        db.Users.AddTag(bannedUser.Uuid, tagBetaTester.Id);
        bannedUser.Ban();
        db.Users.Save(bannedUser);

        // 5. Seed messages
        // Channel 1 ('General'): 68 messages (>= 65 required to test 50-item pagination)
        SeedMessages(db, generalChannelId,
        [
            (alice.Uuid, "Welcome everyone to the new WeText node! Feel free to test out channels and drop feedback."),
            (marcus.Uuid, "Morning folks! Glad to see the migration went smoothly overnight."),
            (elena.Uuid, "Hey all, message ordering and ChannelMessageId sequencing look rock solid so far."),
            (devon.Uuid, "Monitoring dashboards are green. SQLite write latency is sitting under 2ms."),
            (kenji.Uuid, "Nice work Devon. Did you enable WAL mode on the production database file?"),
            (devon.Uuid, "Yep, WAL mode and normal synchronous are both active. Checkpoints are running cleanly."),
            (sophia.Uuid, "Hi everyone! Excited to try out the new build today."),
            (liam.Uuid, "Welcome Sophia! Let us know if you hit any weirdness with avatar uploads."),
            (nina.Uuid, "Hello from London! Just got my JWT token refreshed and logged right in."),
            (lucas.Uuid, "Hey everyone, I am new here. How do the private channels work?"),
            (alice.Uuid, "Welcome Lucas! Public channels like General are open to everyone, while tag-restricted ones unlock automatically based on your assigned tags."),
            (lucas.Uuid, "Got it, that makes total sense. Clean permission model."),
            (marcus.Uuid, "If anyone needs help navigating the server or has questions about community guidelines, ping me anytime."),
            (elena.Uuid, "Has anyone tested loading older message history yet? We want to be sure pagination behaves smoothly."),
            (sophia.Uuid, "I scrolled up a bit earlier, though there were only a handful of messages at the time."),
            (kenji.Uuid, "Once this channel crosses 50 messages, the client should start fetching pages in chunks of 50."),
            (liam.Uuid, "Good excuse for us to keep chatting and stress-test the scroll loader."),
            (nina.Uuid, "I am doing my part! How is everyone's week going so far?"),
            (devon.Uuid, "Busy week wrapping up container upgrades, finally catching a breather this afternoon."),
            (alice.Uuid, "Same here. Moving everything onto .NET 10 shaved a noticeable chunk off our startup time."),
            (elena.Uuid, "The NativeAOT and runtime improvements in .NET 10 really shine for lightweight self-hosted nodes."),
            (marcus.Uuid, "For sure. Even on a modest VPS, CPU usage is barely registering."),
            (lucas.Uuid, "Are there other public channels besides General right now?"),
            (kenji.Uuid, "Yes, check out #random for off-topic chat and #announcements for release notes."),
            (lucas.Uuid, "Awesome, joining both now."),
            (sophia.Uuid, "Quick question: is Markdown supported in messages yet, or is everything plain text for now?"),
            (elena.Uuid, "Plain text on the backend right now so payloads stay lightweight and predictable, though inline formatting is on the roadmap."),
            (nina.Uuid, "Honestly, clean plain text feels refreshing compared to bloated chat apps."),
            (liam.Uuid, "Agreed. Fast sync and zero clutter beat animated stickers any day."),
            (devon.Uuid, "Speaking of speed, federation sync between our primary and secondary test nodes took under 150ms."),
            (alice.Uuid, "That is huge. Decentralized messaging only feels natural when latency stays invisible."),
            (marcus.Uuid, "By the way, we cleaned up a spam account earlier today so the public feed stays readable."),
            (kenji.Uuid, "Thanks for jumping on that quickly, Marcus."),
            (sophia.Uuid, "Appreciate the active moderation! Public decentralized rooms can get noisy fast without it."),
            (elena.Uuid, "How are avatars rendering for everyone? Mine loaded right away after upload."),
            (nina.Uuid, "Mine looks crisp! Glad PNG transparency is preserved."),
            (kenji.Uuid, "I still haven't uploaded a profile picture yet, running the default fallback initials for now."),
            (lucas.Uuid, "Same here, default initials actually look pretty sharp."),
            (devon.Uuid, "I noticed users without a pseudo fall back cleanly to their username in the sidebar."),
            (alice.Uuid, "Yep, pseudo is completely optional. If it is null, the UI displays the JWT username instead."),
            (liam.Uuid, "That is super convenient when onboarding via an existing identity provider."),
            (marcus.Uuid, "Anyone here attending the distributed systems meetup next Thursday?"),
            (elena.Uuid, "I will be tuning into the livestream! There is a great talk on local-first sync engines."),
            (kenji.Uuid, "Drop the link in #random if you have it handy, I would love to watch that too."),
            (elena.Uuid, "Will do right after lunch."),
            (sophia.Uuid, "We just passed 45 messages in this channel, almost at the first 50-message page boundary!"),
            (nina.Uuid, "Let's push it past 65 so we can verify both the initial page and the second slice."),
            (devon.Uuid, "Checking query plans on the messages table while you all do that."),
            (devon.Uuid, "Index scan on (ChannelId, ChannelMessageId) is being used as expected—zero full table scans."),
            (alice.Uuid, "That is message #50 right around here! Next messages will spill onto page two."),
            (lucas.Uuid, "Exciting times—officially testing page two pagination in real time."),
            (marcus.Uuid, "Smooth as butter on my end. No flicker when scrolling back up."),
            (liam.Uuid, "Same on desktop, scroll position stays anchored properly when older batches prepend."),
            (kenji.Uuid, "Keep an eye out for any off-by-one gaps in ChannelMessageId sequences."),
            (elena.Uuid, "Just checked the sequence numbers from 1 through 55—strictly contiguous, no gaps."),
            (sophia.Uuid, "What is everyone working on for the rest of the day?"),
            (nina.Uuid, "Writing up a few edge-case test scenarios for tag permission updates."),
            (lucas.Uuid, "Exploring the codebase and getting familiar with how repositories are structured."),
            (devon.Uuid, "Rotating staging TLS certificates and running a backup drill."),
            (alice.Uuid, "Reviewing pull requests and preparing tomorrow's milestone checklist."),
            (marcus.Uuid, "Drafting the welcome FAQ so newcomers have a quick reference guide."),
            (kenji.Uuid, "Refactoring a couple of repository integration tests to keep them deterministic."),
            (liam.Uuid, "Profiling memory allocations under concurrent message bursts."),
            (elena.Uuid, "Pairing with Kenji later to verify tag-based channel filtering edge cases."),
            (sophia.Uuid, "Sounds like a productive afternoon across the board."),
            (nina.Uuid, "Definitely! And we are officially well past 65 messages in General now."),
            (alice.Uuid, "Pagination dataset looks great. Thanks everyone for helping populate the channel!"),
            (devon.Uuid, "Database metrics still flat and healthy. Ready whenever QA wants to run their sweep.")
        ]);

        // Public channel 'random' (14 messages)
        SeedMessages(db, randomChannel.Id,
        [
            (kenji.Uuid, "Here is that local-first conference stream link I mentioned earlier: https://example.org/local-first-conf"),
            (elena.Uuid, "Bookmarked, thanks Kenji! The CRDT session at 2 PM looks especially good."),
            (liam.Uuid, "Anyone else trying to cut back on afternoon espresso, or is it a lost cause?"),
            (devon.Uuid, "Completely lost cause during release week. Switched to pour-over though, slightly gentler."),
            (sophia.Uuid, "Matcha in the afternoon saved my sleep schedule honestly."),
            (nina.Uuid, "I made that switch last month! Takes a few days to adjust, then energy feels way steadier."),
            (marcus.Uuid, "Meanwhile I am over here brewing a fresh pot at 4 PM like a menace."),
            (lucas.Uuid, "What kind of mechanical keyboards are people using here? Looking for a quiet tactile switch."),
            (kenji.Uuid, "Boba U4 silent tactiles are tough to beat if you share an office or hop on voice calls."),
            (alice.Uuid, "Seconding Boba U4s. Put them in a 75% board last year and never looked back."),
            (lucas.Uuid, "Awesome, adding those to my shortlist. Appreciate the recommendation!"),
            (devon.Uuid, "Any hikers in the group? Planning a ridge trail loop this Saturday if the weather holds."),
            (sophia.Uuid, "Count me jealous—forecast here calls for rain all weekend, so it is board games indoors for me."),
            (elena.Uuid, "Rainy weekends are prime time for baking sourdough and catching up on reading.")
        ]);

        // Public channel 'announcements' (12 messages)
        SeedMessages(db, announcementsChannel.Id,
        [
            (alice.Uuid, "Announcement: Our primary WeText server has been upgraded to .NET 10 with zero downtime."),
            (devon.Uuid, "Automated encrypted SQLite snapshots are now scheduled every 6 hours to off-site object storage."),
            (kenji.Uuid, "Release v0.9.4 is live: improved keyset pagination for channels with high message volume."),
            (elena.Uuid, "Tag-based access control is now enforced at the repository query layer across all endpoints."),
            (marcus.Uuid, "Reminder: Please review the community code of conduct pinned in our onboarding docs."),
            (lucas.Uuid, "Quick question—will scheduled maintenance windows be posted in this channel ahead of time?"),
            (alice.Uuid, "Yes! Any planned maintenance will always be announced here at least 24 hours in advance."),
            (sophia.Uuid, "Love how transparent the changelog notes are. Makes testing specific fixes much easier."),
            (liam.Uuid, "Heads-up: Federation discovery endpoints will undergo a brief certificate rotation this Sunday at 02:00 UTC."),
            (devon.Uuid, "Existing active sessions will not be interrupted during the Sunday rotation."),
            (nina.Uuid, "Thanks for the clear heads-up, Devon and Liam."),
            (alice.Uuid, "Stay tuned for next week's post covering custom profile badges and webhook integrations.")
        ]);

        // Restricted channel 'staff-lounge' [Admin, Moderator] -> ONLY alice, marcus, kenji (13 messages)
        SeedMessages(db, staffLoungeChannel.Id,
        [
            (marcus.Uuid, "Flagging a quick update: I banned troll.account99 after they posted automated spam links in test threads."),
            (alice.Uuid, "Confirmed in the audit log—IsBanned is persisted and their active tokens are rejected across all channels."),
            (kenji.Uuid, "Good catch Marcus. Did they manage to post anything in General before the ban?"),
            (marcus.Uuid, "Caught them before they spammed General, so the public timeline stayed completely clean."),
            (alice.Uuid, "Let's make sure we keep at least two moderators covering peak European and North American hours."),
            (kenji.Uuid, "I can cover late evenings UTC while debugging deployment pipelines."),
            (marcus.Uuid, "And I have mornings and afternoons UTC covered. That gives us pretty solid overlap."),
            (alice.Uuid, "Perfect. Also, please double-check before granting the Dev or Ops tags to external contributors."),
            (kenji.Uuid, "Agreed. BetaTester should be the default tag for community testers until they need infra visibility."),
            (marcus.Uuid, "Makes sense. Should we create a dedicated onboarding tag later or keep tagless users as standard members?"),
            (alice.Uuid, "Keeping standard members tagless is cleaner—zero tags means public access by default with no extra rows."),
            (kenji.Uuid, "Plus it keeps the JWT claim-to-tag sync dead simple."),
            (marcus.Uuid, "Works for me. Let's review tag assignments again at Friday's sync.")
        ]);

        // Restricted channel 'engineering' [Dev, Ops] -> ONLY alice, elena, devon, kenji, liam (15 messages)
        SeedMessages(db, engineeringChannel.Id,
        [
            (elena.Uuid, "Pushed a branch optimizing the channel access query so tag intersection uses an EXISTS subquery."),
            (kenji.Uuid, "Nice, that avoids duplicate channel rows when a user shares multiple tags with the same channel."),
            (devon.Uuid, "Benchmarked it against a 10k-channel fixture—execution time dropped from 14ms to 1.1ms."),
            (liam.Uuid, "Are we setting PRAGMA busy_timeout = 5000 on every pooled SQLite connection?"),
            (devon.Uuid, "Yes, configured right in the connection interceptor so concurrent writes never throw SQLITE_BUSY prematurely."),
            (alice.Uuid, "Make sure foreign_keys = ON is also enforced on every connection open, not just during migrations."),
            (elena.Uuid, "Verified—both PRAGMAs run in the connection factory initialization hook."),
            (kenji.Uuid, "How are we handling ChannelMessageId generation under concurrent inserts?"),
            (elena.Uuid, "It is computed atomically inside the write transaction scoped per ChannelId."),
            (liam.Uuid, "I ran a 20-thread burst test earlier and got zero primary key or unique constraint collisions."),
            (devon.Uuid, "Memory footprint in the .NET 10 container stayed flat at 68 MB throughout that entire burst test."),
            (alice.Uuid, "That is awesome. Let's add that burst test into our CI suite before tagging v1.0.0."),
            (kenji.Uuid, "I will wire it into the GitHub Actions workflow this afternoon."),
            (liam.Uuid, "Ping me when the PR is up and I will verify the container resource limits alongside it."),
            (elena.Uuid, "Will do, thanks team!")
        ]);

        // Restricted channel 'beta-feedback' [Dev, BetaTester] -> ONLY alice, elena, kenji, sophia, liam, nina (14 messages)
        SeedMessages(db, betaFeedbackChannel.Id,
        [
            (sophia.Uuid, "Testing report: channel switching feels super snappy, even when jumping between restricted and public rooms."),
            (nina.Uuid, "Found a minor UI quirk: when a user has no pseudo set, the tooltip still shows an empty parentheses pair."),
            (elena.Uuid, "Good catch Nina! That is a template formatting bug on null pseudos—filing an issue now."),
            (liam.Uuid, "Also tested uploading a 2 MB avatar PNG; resizing and serving from /uploads/avatars worked on the first try."),
            (sophia.Uuid, "What happens if someone uploads a non-PNG file renamed with a .png extension?"),
            (kenji.Uuid, "The upload handler inspects magic bytes on the server side, so spoofed headers get rejected with a 400."),
            (nina.Uuid, "Tested that exact case five minutes ago—can confirm it properly rejects a renamed JPEG."),
            (alice.Uuid, "Love seeing thorough negative testing from the beta crew."),
            (sophia.Uuid, "One small feature request: keyboard shortcut to jump directly to the next unread channel."),
            (elena.Uuid, "Alt+Up and Alt+Down are on our short list for the next beta drop."),
            (liam.Uuid, "Pagination in General also behaved cleanly when I scrolled past the 50-message boundary."),
            (nina.Uuid, "Agreed, no duplicate messages rendered at the page seam."),
            (kenji.Uuid, "Thanks for verifying the seam boundary—off-by-one bugs there are notorious."),
            (alice.Uuid, "Keep the feedback coming! Everything logged here goes straight into our pre-release triage.")
        ]);
    }

    private static void SeedMessages(
        WeTextDb db,
        int channelId,
        IReadOnlyList<(string UserUuid, string Content)> messages)
    {
        foreach (var (userUuid, content) in messages)
        {
            db.Messages.Create(channelId, userUuid, content);
        }
    }
}

