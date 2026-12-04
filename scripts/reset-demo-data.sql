/*
  HunarLink: reset the database to a clean demo story for two members.

  Deletes every member account and everything attached to it (requests, bids,
  wallets, transactions, ratings, skills, activity). Keeps the Admin account,
  categories and areas. Then creates:

    Saad Ali       saad@gmail.com    password: Passw0rd!   (Gulshan-e-Iqbal, Karachi)
    Ansar Hussain  ansar@gmail.com   password: Passw0rd!   (North Nazimabad, Karachi)

  Both members request AND provide services, like real HunarLink users.
  All times are relative to "now", so the dashboard always looks recent.
  Every credit movement is a ledger entry; wallet balances equal the ledger sum.

  Run from YOUR OWN terminal (not Claude's shell), after starting the API once
  so the seeder has created the categories and areas:
    sqlcmd -S "(localdb)\MSSQLLocalDB" -d "Hunar-Link" -E -b -f 65001 -i scripts\reset-demo-data.sql

  Safe to re-run: use it to restore the demo after a live presentation.
*/
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;   -- required by the filtered unique index on Users.Phone
SET ANSI_NULLS ON;
BEGIN TRANSACTION;

------------------------------------------------------------------------------
-- 1. Wipe member data (admin, categories and areas stay)
------------------------------------------------------------------------------
DECLARE @admin UNIQUEIDENTIFIER = (SELECT TOP 1 Id FROM Users WHERE Role = N'Admin');

DELETE FROM ChatMessages;
DELETE FROM Ratings;
DELETE FROM CreditTransactions;
DELETE FROM ActivityLogs;
DELETE FROM SkillProfiles;
UPDATE ServiceRequests SET AssignedBidId = NULL;
DELETE FROM Bids;
DELETE FROM ServiceRequests;
DELETE FROM Wallets WHERE UserId <> ISNULL(@admin, '00000000-0000-0000-0000-000000000000');
DELETE FROM Users   WHERE Id     <> ISNULL(@admin, '00000000-0000-0000-0000-000000000000');

------------------------------------------------------------------------------
-- 2. Reference data
------------------------------------------------------------------------------
DECLARE @now DATETIME2 = SYSUTCDATETIME();
DECLARE @hash NVARCHAR(200) = N'$2a$11$9QZzpoSRuL5PHsd/694tdOEjRXciaQXIYfY1UPUi6pBS8YyUwDUnO';   -- BCrypt of Passw0rd!

DECLARE @gulshan UNIQUEIDENTIFIER   = (SELECT Id FROM Locations WHERE AreaName = N'Gulshan-e-Iqbal');
DECLARE @northNaz UNIQUEIDENTIFIER  = (SELECT Id FROM Locations WHERE AreaName = N'North Nazimabad');
DECLARE @catPlumb UNIQUEIDENTIFIER  = (SELECT Id FROM Categories WHERE Name = N'Plumbing');
DECLARE @catElec UNIQUEIDENTIFIER   = (SELECT Id FROM Categories WHERE Name = N'Electrician');
DECLARE @catAC UNIQUEIDENTIFIER     = (SELECT Id FROM Categories WHERE Name = N'AC & Appliance Repair');
DECLARE @catTutor UNIQUEIDENTIFIER  = (SELECT Id FROM Categories WHERE Name = N'Tutoring');
DECLARE @catDesign UNIQUEIDENTIFIER = (SELECT Id FROM Categories WHERE Name = N'Design');
DECLARE @catIT UNIQUEIDENTIFIER     = (SELECT Id FROM Categories WHERE Name = N'IT & Tech Support');
DECLARE @catClean UNIQUEIDENTIFIER  = (SELECT Id FROM Categories WHERE Name = N'Cleaning');
DECLARE @catDeliv UNIQUEIDENTIFIER  = (SELECT Id FROM Categories WHERE Name = N'Delivery');

IF @gulshan IS NULL OR @northNaz  IS NULL OR @catPlumb IS NULL OR @catElec IS NULL OR @catAC IS NULL OR @catTutor IS NULL
   OR @catDesign IS NULL OR @catIT IS NULL OR @catClean IS NULL OR @catDeliv IS NULL
    THROW 50001, 'Categories/areas are missing. Start the API once so DbSeeder creates them, then re-run.', 1;

-- hours-ago helper
DECLARE @t TABLE (k NVARCHAR(10) PRIMARY KEY, h INT);

------------------------------------------------------------------------------
-- 3. Members + wallets
------------------------------------------------------------------------------
DECLARE @saad UNIQUEIDENTIFIER = NEWID(), @ansar UNIQUEIDENTIFIER = NEWID();
DECLARE @wSaad UNIQUEIDENTIFIER = NEWID(), @wAnsar UNIQUEIDENTIFIER = NEWID();
DECLARE @joined DATETIME2 = DATEADD(HOUR, -1080, @now);   -- 45 days ago

INSERT INTO Users (Id, FullName, Email, Phone, PasswordHash, Role, Bio, IsEmailVerified, IsActive, DefaultLocationId, WelcomeCreditsGrantedAtUtc, CreatedAtUtc)
VALUES
 (@saad,  N'Saad Ali',      N'saad@gmail.com',  N'03000000011', @hash, N'Member',
  N'BSCS final-year student. I fix laptops, set up Windows and Wi-Fi, design logos and teach programming.',
  1, 1, @gulshan, @joined, @joined),
 (@ansar, N'Ansar Hussain', N'ansar@gmail.com', N'03000000012', @hash, N'Member',
  N'BSCS final-year student who is handy around the house: plumbing, electrical fittings and weekend deep cleaning.',
  1, 1, @northNaz , DATEADD(HOUR, 2, @joined), DATEADD(HOUR, 2, @joined));

INSERT INTO Wallets (Id, UserId, Balance, CreatedAtUtc, UpdatedAtUtc)
VALUES (@wSaad, @saad, 80, @joined, @now),
       (@wAnsar, @ansar, 45, DATEADD(HOUR, 2, @joined), @now);

INSERT INTO SkillProfiles (Id, UserId, CategoryId, Description, CreatedAtUtc) VALUES
 (NEWID(), @saad,  @catIT,     N'Laptop repair and Windows installation', @joined),
 (NEWID(), @saad,  @catIT,     N'Wi-Fi and router setup',                 @joined),
 (NEWID(), @saad,  @catDesign, N'Logos and social media posts',           @joined),
 (NEWID(), @saad,  @catTutor,  N'Programming tutoring: Python and C++',   @joined),
 (NEWID(), @ansar, @catPlumb,  N'Leaks, taps and geysers',                DATEADD(HOUR, 2, @joined)),
 (NEWID(), @ansar, @catElec,   N'Fans, switches and wiring',          DATEADD(HOUR, 2, @joined)),
 (NEWID(), @ansar, @catClean,  N'Deep cleaning for homes',                DATEADD(HOUR, 2, @joined)),
 (NEWID(), @ansar, @catDeliv,  N'Local pick-up and drop in Karachi',       DATEADD(HOUR, 2, @joined));

------------------------------------------------------------------------------
-- 4. Service requests (all start Open; bids are attached below)
------------------------------------------------------------------------------
DECLARE @r1 UNIQUEIDENTIFIER = NEWID(), @r2 UNIQUEIDENTIFIER = NEWID(), @r3 UNIQUEIDENTIFIER = NEWID(),
        @r4 UNIQUEIDENTIFIER = NEWID(), @r5 UNIQUEIDENTIFIER = NEWID(), @r6 UNIQUEIDENTIFIER = NEWID(),
        @r7 UNIQUEIDENTIFIER = NEWID(), @r8 UNIQUEIDENTIFIER = NEWID(), @r9 UNIQUEIDENTIFIER = NEWID(),
        @r10 UNIQUEIDENTIFIER = NEWID();

DECLARE @T1 NVARCHAR(200) = N'Fix leaking kitchen tap';
DECLARE @T2 NVARCHAR(200) = N'Laptop running slow: clean Windows install';
DECLARE @T3 NVARCHAR(200) = N'Logo for my home repair service';
DECLARE @T4 NVARCHAR(200) = N'Install two ceiling fans';
DECLARE @T5 NVARCHAR(200) = N'Python tutoring for my nephew (4 sessions)';
DECLARE @T6 NVARCHAR(200) = N'Geyser not heating water';
DECLARE @T7 NVARCHAR(200) = N'Wi-Fi not reaching upstairs rooms';
DECLARE @T8 NVARCHAR(200) = N'Wedding card design for my sister';
DECLARE @T9 NVARCHAR(200) = N'Deep cleaning before a family dinner';
DECLARE @T10 NVARCHAR(200) = N'AC gas refill';

INSERT INTO ServiceRequests (Id, RequesterId, CategoryId, LocationId, Title, Description, CreditBudget, Status, CreatedAtUtc) VALUES
 (@r1,  @saad,  @catPlumb,  @gulshan,   @T1, N'The kitchen tap has been dripping for a week and the cabinet underneath is getting wet. Need someone with their own tools.', 50, N'Open', DATEADD(HOUR, -960, @now)),
 (@r2,  @ansar, @catIT,     @northNaz , @T2, N'My laptop takes 5 minutes to start. Please back up my files, do a clean Windows 11 install and set up Office and Chrome.', 60, N'Open', DATEADD(HOUR, -840, @now)),
 (@r3,  @ansar, @catDesign, @northNaz , @T3, N'Simple logo for my plumbing and electrical service. Need a PNG for WhatsApp and a print-ready file for a visiting card.', 60, N'Open', DATEADD(HOUR, -672, @now)),
 (@r4,  @saad,  @catElec,   @gulshan,   @T4, N'Two new 56-inch ceiling fans are already bought. Need them installed in the bedroom and the lounge, with the regulators.', 60, N'Open', DATEADD(HOUR, -144, @now)),
 (@r5,  @ansar, @catTutor,  @northNaz , @T5, N'My nephew is in 9th class and wants to learn Python basics. Four one-hour sessions on weekends, online or at home.', 80, N'Open', DATEADD(HOUR, -96, @now)),
 (@r6,  @saad,  @catPlumb,  @gulshan,   @T6, N'Gas geyser lights up but the water stays cold. Probably the thermocouple or the burner. Evenings work best.', 60, N'Open', DATEADD(HOUR, -30, @now)),
 (@r7,  @ansar, @catIT,     @northNaz , @T7, N'Router is on the ground floor and the signal is very weak upstairs. Need advice on an extender or mesh setup and installation.', 40, N'Open', DATEADD(HOUR, -26, @now)),
 (@r8,  @ansar, @catDesign, @northNaz , @T8, N'Digital wedding card in English and Urdu for WhatsApp, plus a print version. Event details will be shared after assigning.', 70, N'Open', DATEADD(HOUR, -10, @now)),
 (@r9,  @saad,  @catClean,  @gulshan,   @T9, N'Two-bedroom flat needs a deep clean on Saturday morning: kitchen, washrooms and windows. Cleaning supplies are available.', 45, N'Open', DATEADD(HOUR, -3, @now)),
 (@r10, @saad,  @catAC,     @gulshan,   @T10, N'Split AC in the bedroom is blowing warm air and needs a gas refill and a service.', 90, N'Open', DATEADD(HOUR, -480, @now));

------------------------------------------------------------------------------
-- 5. Bids
------------------------------------------------------------------------------
DECLARE @b1 UNIQUEIDENTIFIER = NEWID(), @b2 UNIQUEIDENTIFIER = NEWID(), @b3 UNIQUEIDENTIFIER = NEWID(),
        @b4 UNIQUEIDENTIFIER = NEWID(), @b5 UNIQUEIDENTIFIER = NEWID(), @b6 UNIQUEIDENTIFIER = NEWID(),
        @b7 UNIQUEIDENTIFIER = NEWID(), @b10 UNIQUEIDENTIFIER = NEWID();

INSERT INTO Bids (Id, ServiceRequestId, ProviderId, CreditAmount, Message, Status, CreatedAtUtc, UpdatedAtUtc) VALUES
 (@b1,  @r1,  @ansar, 40, N'I can come today after 5 pm with my own tools. I will also check the pipe joint under the sink.', N'Accepted', DATEADD(HOUR, -955, @now), DATEADD(HOUR, -936, @now)),
 (@b2,  @r2,  @saad,  50, N'I will back up everything to a USB first, then do a clean install with all drivers. Same day.',   N'Accepted', DATEADD(HOUR, -836, @now), DATEADD(HOUR, -816, @now)),
 (@b3,  @r3,  @saad,  45, N'Three logo concepts in two days, then one round of changes. You get PNG and PDF files.',          N'Accepted', DATEADD(HOUR, -668, @now), DATEADD(HOUR, -648, @now)),
 (@b4,  @r4,  @ansar, 55, N'Both fans in one visit, about two hours. I will check the ceiling hooks and wiring first.',       N'Accepted', DATEADD(HOUR, -140, @now), DATEADD(HOUR, -120, @now)),
 (@b5,  @r5,  @saad,  60, N'I teach Python to beginners. Four sessions covering variables, loops, functions and a small game.', N'Accepted', DATEADD(HOUR, -90, @now),  DATEADD(HOUR, -72, @now)),
 (@b6,  @r6,  @ansar, 55, N'Sounds like the thermocouple. I can bring a replacement and fix it tomorrow evening.',            N'Submitted', DATEADD(HOUR, -24, @now), NULL),
 (@b7,  @r7,  @saad,  35, N'I will test the signal in each room and set up a mesh extender. I can bring one you can buy at cost.', N'Submitted', DATEADD(HOUR, -20, @now), NULL),
 (@b10, @r10, @ansar, 80, N'Gas refill plus a full service: filters, coil wash and drain pipe.',                               N'Accepted', DATEADD(HOUR, -476, @now), DATEADD(HOUR, -456, @now));

------------------------------------------------------------------------------
-- 6. Job progress (mirrors what assign / start / mark-complete / confirm / cancel write)
------------------------------------------------------------------------------
-- R1-R3 Completed
UPDATE ServiceRequests SET Status = N'Completed', AssignedBidId = @b1,
  AssignedAtUtc = DATEADD(HOUR, -936, @now), StartedAtUtc = DATEADD(HOUR, -912, @now),
  CompletionRequestedAtUtc = DATEADD(HOUR, -909, @now), CompletedAtUtc = DATEADD(HOUR, -907, @now), UpdatedAtUtc = DATEADD(HOUR, -907, @now)
WHERE Id = @r1;
UPDATE ServiceRequests SET Status = N'Completed', AssignedBidId = @b2,
  AssignedAtUtc = DATEADD(HOUR, -816, @now), StartedAtUtc = DATEADD(HOUR, -792, @now),
  CompletionRequestedAtUtc = DATEADD(HOUR, -770, @now), CompletedAtUtc = DATEADD(HOUR, -768, @now), UpdatedAtUtc = DATEADD(HOUR, -768, @now)
WHERE Id = @r2;
UPDATE ServiceRequests SET Status = N'Completed', AssignedBidId = @b3,
  AssignedAtUtc = DATEADD(HOUR, -648, @now), StartedAtUtc = DATEADD(HOUR, -624, @now),
  CompletionRequestedAtUtc = DATEADD(HOUR, -580, @now), CompletedAtUtc = DATEADD(HOUR, -576, @now), UpdatedAtUtc = DATEADD(HOUR, -576, @now)
WHERE Id = @r3;
-- R4 In progress, marked complete by Ansar: Saad can confirm live
UPDATE ServiceRequests SET Status = N'InProgress', AssignedBidId = @b4,
  AssignedAtUtc = DATEADD(HOUR, -120, @now), StartedAtUtc = DATEADD(HOUR, -96, @now),
  CompletionRequestedAtUtc = DATEADD(HOUR, -20, @now), UpdatedAtUtc = DATEADD(HOUR, -20, @now)
WHERE Id = @r4;
-- R5 Assigned to Saad: Saad can start it live
UPDATE ServiceRequests SET Status = N'Assigned', AssignedBidId = @b5,
  AssignedAtUtc = DATEADD(HOUR, -72, @now), UpdatedAtUtc = DATEADD(HOUR, -72, @now)
WHERE Id = @r5;
-- R10 Cancelled by Saad after assigning: escrow refunded
UPDATE ServiceRequests SET Status = N'Cancelled', AssignedBidId = @b10,
  AssignedAtUtc = DATEADD(HOUR, -456, @now), CancelledAtUtc = DATEADD(HOUR, -432, @now),
  CancelledByUserId = @saad, CancellationReason = N'The building maintenance team fixed it.',
  UpdatedAtUtc = DATEADD(HOUR, -432, @now)
WHERE Id = @r10;

-- Service type: design, tutoring and the wedding card are done remotely.
UPDATE ServiceRequests SET ServiceMode = N'Digital' WHERE Id IN (@r3, @r5, @r8);

-- Visit charges on the on-site bids (part of the bid, kept only if the
-- provider arrives and the job does not go ahead).
UPDATE Bids SET VisitCharge = 10 WHERE Id IN (@b1, @b4, @b6, @b10);
UPDATE Bids SET VisitCharge = 5  WHERE Id IN (@b2, @b7);

-- Arrival codes for the assigned on-site jobs; Ansar checked in for the fans.
UPDATE ServiceRequests SET ArrivalCode = N'4821', ArrivedAtUtc = DATEADD(HOUR, -97, @now) WHERE Id = @r4;
UPDATE ServiceRequests SET ArrivalCode = N'7305' WHERE Id IN (@r1, @r2, @r10);
UPDATE ServiceRequests SET ArrivedAtUtc = StartedAtUtc WHERE Id IN (@r1, @r2);

------------------------------------------------------------------------------
-- 6b. Chat messages
------------------------------------------------------------------------------
INSERT INTO ChatMessages (Id, ServiceRequestId, ProviderId, SenderId, Body, ReadAtUtc, CreatedAtUtc) VALUES
 -- Geyser (Saad requests, Ansar asks before bidding)
 (NEWID(), @r6, @ansar, @ansar, N'Assalam o Alaikum. Is it a gas geyser or electric? Can you send a photo of the burner area?', DATEADD(HOUR, -29, @now), DATEADD(HOUR, -29, @now)),
 (NEWID(), @r6, @ansar, @saad,  N'Walaikum Assalam. Gas geyser, about 6 years old. The pilot lights but the main burner goes off after a minute.', DATEADD(HOUR, -28, @now), DATEADD(HOUR, -28, @now)),
 (NEWID(), @r6, @ansar, @ansar, N'That sounds like the thermocouple. I will bid 55 with a 10 credit visit charge. If it turns out to be the gas valve I will send a revised quote before doing anything.', DATEADD(HOUR, -25, @now), DATEADD(HOUR, -25, @now)),
 (NEWID(), @r6, @ansar, @saad,  N'Okay, that works. I will check the bids tonight.', NULL, DATEADD(HOUR, -23, @now)),
 -- Wedding card (Ansar requests, Saad asks before bidding)
 (NEWID(), @r8, @saad,  @saad,  N'Hi Ansar, do you want a floral design or something simple? And which colours for the wedding?', DATEADD(HOUR, -9, @now), DATEADD(HOUR, -9, @now)),
 (NEWID(), @r8, @saad,  @ansar, N'Something simple with maroon and gold. Names in both English and Urdu please.', NULL, DATEADD(HOUR, -8, @now)),
 -- Ceiling fans (in progress)
 (NEWID(), @r4, @ansar, @ansar, N'Both fans are installed and the regulators are working. Please check and confirm when you can.', NULL, DATEADD(HOUR, -20, @now));


------------------------------------------------------------------------------
-- 7. Credit ledger (Saad ends at 80, Ansar at 45)
------------------------------------------------------------------------------
INSERT INTO CreditTransactions (Id, WalletId, Type, Amount, RelatedServiceRequestId, TimestampUtc, Description, CreatedAtUtc)
SELECT NEWID(), w, ty, amt, rq, DATEADD(HOUR, -h, @now), d, DATEADD(HOUR, -h, @now) FROM (VALUES
 -- Saad: +100 -40 +50 +20 +45 -80 +80 -40 -55 = 80
 (@wSaad,  N'AdminAdjustment', 100, NULL, 1080, N'Welcome credits'),
 (@wSaad,  N'Spend',            40, @r1,   936, N'Held for "' + @T1 + N'" — assigned to Ansar Hussain'),
 (@wSaad,  N'Earn',             50, @r2,   768, N'Earned for "' + @T2 + N'"'),
 (@wSaad,  N'AdminAdjustment',  20, @r2,   768, N'First completed job bonus'),
 (@wSaad,  N'Earn',             45, @r3,   576, N'Earned for "' + @T3 + N'"'),
 (@wSaad,  N'Spend',            80, @r10,  456, N'Held for "' + @T10 + N'" — assigned to Ansar Hussain'),
 (@wSaad,  N'Refund',           80, @r10,  432, N'Refund for cancelled "' + @T10 + N'"'),
 (@wSaad,  N'TransferOut',      40, NULL,  360, N'Transfer to Ansar Hussain · Thanks for checking the switchboard'),
 (@wSaad,  N'Spend',            55, @r4,   120, N'Held for "' + @T4 + N'" — assigned to Ansar Hussain'),
 -- Ansar: +100 +40 +20 -50 -45 +40 -60 = 45
 (@wAnsar, N'AdminAdjustment', 100, NULL, 1078, N'Welcome credits'),
 (@wAnsar, N'Earn',             40, @r1,   907, N'Earned for "' + @T1 + N'"'),
 (@wAnsar, N'AdminAdjustment',  20, @r1,   907, N'First completed job bonus'),
 (@wAnsar, N'Spend',            50, @r2,   816, N'Held for "' + @T2 + N'" — assigned to Saad Ali'),
 (@wAnsar, N'Spend',            45, @r3,   648, N'Held for "' + @T3 + N'" — assigned to Saad Ali'),
 (@wAnsar, N'TransferIn',       40, NULL,  360, N'Transfer from Saad Ali · Thanks for checking the switchboard'),
 (@wAnsar, N'Spend',            60, @r5,    72, N'Held for "' + @T5 + N'" — assigned to Saad Ali')
) v(w, ty, amt, rq, h, d);

------------------------------------------------------------------------------
-- 8. Ratings (Saad has not rated R3 yet: "Rate" can be shown live)
------------------------------------------------------------------------------
INSERT INTO Ratings (Id, ServiceRequestId, RaterId, RateeId, Score, Comment, CreatedAtUtc) VALUES
 (NEWID(), @r1, @saad,  @ansar, 5, N'Fixed the leak in 30 minutes and cleaned up afterwards. Highly recommended.', DATEADD(HOUR, -906, @now)),
 (NEWID(), @r1, @ansar, @saad,  5, N'Clear instructions and confirmed the job quickly.',                          DATEADD(HOUR, -905, @now)),
 (NEWID(), @r2, @ansar, @saad,  5, N'Laptop feels new. He backed up all my files before starting.',               DATEADD(HOUR, -766, @now)),
 (NEWID(), @r2, @saad,  @ansar, 4, N'Friendly and replied fast. The laptop was ready when promised.',             DATEADD(HOUR, -760, @now)),
 (NEWID(), @r3, @ansar, @saad,  4, N'Good logo and fair price. Needed one extra round of changes.',               DATEADD(HOUR, -574, @now));

------------------------------------------------------------------------------
-- 9. Activity feed (same wording the services write)
------------------------------------------------------------------------------
INSERT INTO ActivityLogs (Id, UserId, Action, Details, TimestampUtc, CreatedAtUtc)
SELECT NEWID(), u, a, d, DATEADD(HOUR, -h, @now), DATEADD(HOUR, -h, @now) FROM (VALUES
 -- R1: Saad requests, Ansar provides
 (@saad,  N'Request posted',     N'You posted "' + @T1 + N'" with a budget of 50 credits.', 960),
 (@ansar, N'Bid placed',         N'You bid 40 credits on "' + @T1 + N'".', 955),
 (@saad,  N'New bid received',   N'A provider bid 40 credits on "' + @T1 + N'".', 955),
 (@saad,  N'Bid assigned',       N'You assigned Ansar Hussain''s bid of 40 credits on "' + @T1 + N'".', 936),
 (@ansar, N'Bid accepted',       N'Your bid of 40 credits on "' + @T1 + N'" was accepted.', 936),
 (@ansar, N'Job started',        N'You started work on "' + @T1 + N'".', 912),
 (@saad,  N'Job started',        N'Ansar Hussain started work on "' + @T1 + N'".', 912),
 (@ansar, N'Job marked complete',N'You marked "' + @T1 + N'" complete. Waiting for confirmation.', 909),
 (@saad,  N'Job marked complete',N'"' + @T1 + N'" was marked complete. Confirm to release 40 credits.', 909),
 (@saad,  N'Job completed',      N'You confirmed "' + @T1 + N'". 40 credits released to Ansar Hussain.', 907),
 (@ansar, N'Credits earned',     N'40 credits added for "' + @T1 + N'".', 907),
 (@ansar, N'First job bonus',    N'Bonus: 20 extra credits for completing your first job.', 907),
 (@ansar, N'New review',         N'You received 5 stars for "' + @T1 + N'". "Fixed the leak in 30 minutes and cleaned up afterwards. Highly recommended."', 906),
 (@saad,  N'Review submitted',   N'You rated Ansar Hussain 5 stars for "' + @T1 + N'".', 906),
 (@saad,  N'New review',         N'You received 5 stars for "' + @T1 + N'". "Clear instructions and confirmed the job quickly."', 905),
 (@ansar, N'Review submitted',   N'You rated Saad Ali 5 stars for "' + @T1 + N'".', 905),
 -- R2: Ansar requests, Saad provides
 (@ansar, N'Request posted',     N'You posted "' + @T2 + N'" with a budget of 60 credits.', 840),
 (@saad,  N'Bid placed',         N'You bid 50 credits on "' + @T2 + N'".', 836),
 (@ansar, N'New bid received',   N'A provider bid 50 credits on "' + @T2 + N'".', 836),
 (@ansar, N'Bid assigned',       N'You assigned Saad Ali''s bid of 50 credits on "' + @T2 + N'".', 816),
 (@saad,  N'Bid accepted',       N'Your bid of 50 credits on "' + @T2 + N'" was accepted.', 816),
 (@saad,  N'Job started',        N'You started work on "' + @T2 + N'".', 792),
 (@ansar, N'Job started',        N'Saad Ali started work on "' + @T2 + N'".', 792),
 (@saad,  N'Job marked complete',N'You marked "' + @T2 + N'" complete. Waiting for confirmation.', 770),
 (@ansar, N'Job marked complete',N'"' + @T2 + N'" was marked complete. Confirm to release 50 credits.', 770),
 (@ansar, N'Job completed',      N'You confirmed "' + @T2 + N'". 50 credits released to Saad Ali.', 768),
 (@saad,  N'Credits earned',     N'50 credits added for "' + @T2 + N'".', 768),
 (@saad,  N'First job bonus',    N'Bonus: 20 extra credits for completing your first job.', 768),
 (@saad,  N'New review',         N'You received 5 stars for "' + @T2 + N'". "Laptop feels new. He backed up all my files before starting."', 766),
 (@ansar, N'Review submitted',   N'You rated Saad Ali 5 stars for "' + @T2 + N'".', 766),
 (@ansar, N'New review',         N'You received 4 stars for "' + @T2 + N'". "Friendly and replied fast. The laptop was ready when promised."', 760),
 (@saad,  N'Review submitted',   N'You rated Ansar Hussain 4 stars for "' + @T2 + N'".', 760),
 -- R3: Ansar requests, Saad provides
 (@ansar, N'Request posted',     N'You posted "' + @T3 + N'" with a budget of 60 credits.', 672),
 (@saad,  N'Bid placed',         N'You bid 45 credits on "' + @T3 + N'".', 668),
 (@ansar, N'New bid received',   N'A provider bid 45 credits on "' + @T3 + N'".', 668),
 (@ansar, N'Bid assigned',       N'You assigned Saad Ali''s bid of 45 credits on "' + @T3 + N'".', 648),
 (@saad,  N'Bid accepted',       N'Your bid of 45 credits on "' + @T3 + N'" was accepted.', 648),
 (@saad,  N'Job started',        N'You started work on "' + @T3 + N'".', 624),
 (@ansar, N'Job started',        N'Saad Ali started work on "' + @T3 + N'".', 624),
 (@saad,  N'Job marked complete',N'You marked "' + @T3 + N'" complete. Waiting for confirmation.', 580),
 (@ansar, N'Job marked complete',N'"' + @T3 + N'" was marked complete. Confirm to release 45 credits.', 580),
 (@ansar, N'Job completed',      N'You confirmed "' + @T3 + N'". 45 credits released to Saad Ali.', 576),
 (@saad,  N'Credits earned',     N'45 credits added for "' + @T3 + N'".', 576),
 (@saad,  N'New review',         N'You received 4 stars for "' + @T3 + N'". "Good logo and fair price. Needed one extra round of changes."', 574),
 (@ansar, N'Review submitted',   N'You rated Saad Ali 4 stars for "' + @T3 + N'".', 574),
 -- R10: assigned then cancelled by Saad, refunded
 (@saad,  N'Request posted',     N'You posted "' + @T10 + N'" with a budget of 90 credits.', 480),
 (@ansar, N'Bid placed',         N'You bid 80 credits on "' + @T10 + N'".', 476),
 (@saad,  N'New bid received',   N'A provider bid 80 credits on "' + @T10 + N'".', 476),
 (@saad,  N'Bid assigned',       N'You assigned Ansar Hussain''s bid of 80 credits on "' + @T10 + N'".', 456),
 (@ansar, N'Bid accepted',       N'Your bid of 80 credits on "' + @T10 + N'" was accepted.', 456),
 (@saad,  N'Job cancelled',      N'You cancelled "' + @T10 + N'". 80 credits were returned to your wallet.', 432),
 (@ansar, N'Job cancelled',      N'Saad Ali cancelled "' + @T10 + N'". Reason: The building maintenance team fixed it.', 432),
 -- Transfer
 (@saad,  N'Credits sent',       N'You sent 40 credits to Ansar Hussain.', 360),
 (@ansar, N'Credits received',   N'Saad Ali sent you 40 credits.', 360),
 -- R4: in progress, awaiting Saad's confirmation
 (@saad,  N'Request posted',     N'You posted "' + @T4 + N'" with a budget of 60 credits.', 144),
 (@ansar, N'Bid placed',         N'You bid 55 credits on "' + @T4 + N'".', 140),
 (@saad,  N'New bid received',   N'A provider bid 55 credits on "' + @T4 + N'".', 140),
 (@saad,  N'Bid assigned',       N'You assigned Ansar Hussain''s bid of 55 credits on "' + @T4 + N'".', 120),
 (@ansar, N'Bid accepted',       N'Your bid of 55 credits on "' + @T4 + N'" was accepted.', 120),
 (@ansar, N'Job started',        N'You started work on "' + @T4 + N'".', 96),
 (@saad,  N'Job started',        N'Ansar Hussain started work on "' + @T4 + N'".', 96),
 (@ansar, N'Job marked complete',N'You marked "' + @T4 + N'" complete. Waiting for confirmation.', 20),
 (@saad,  N'Job marked complete',N'"' + @T4 + N'" was marked complete. Confirm to release 55 credits.', 20),
 -- R5: assigned to Saad, not started yet
 (@ansar, N'Request posted',     N'You posted "' + @T5 + N'" with a budget of 80 credits.', 96),
 (@saad,  N'Bid placed',         N'You bid 60 credits on "' + @T5 + N'".', 90),
 (@ansar, N'New bid received',   N'A provider bid 60 credits on "' + @T5 + N'".', 90),
 (@ansar, N'Bid assigned',       N'You assigned Saad Ali''s bid of 60 credits on "' + @T5 + N'".', 72),
 (@saad,  N'Bid accepted',       N'Your bid of 60 credits on "' + @T5 + N'" was accepted.', 72),
 -- R6 / R7: open with one bid each
 (@saad,  N'Request posted',     N'You posted "' + @T6 + N'" with a budget of 60 credits.', 30),
 (@ansar, N'Request posted',     N'You posted "' + @T7 + N'" with a budget of 40 credits.', 26),
 (@ansar, N'Bid placed',         N'You bid 55 credits on "' + @T6 + N'".', 24),
 (@saad,  N'New bid received',   N'A provider bid 55 credits on "' + @T6 + N'".', 24),
 (@saad,  N'Bid placed',         N'You bid 35 credits on "' + @T7 + N'".', 20),
 (@ansar, N'New bid received',   N'A provider bid 35 credits on "' + @T7 + N'".', 20),
 -- R8 / R9: open, no bids yet
 (@ansar, N'Request posted',     N'You posted "' + @T8 + N'" with a budget of 70 credits.', 10),
 (@saad,  N'Request posted',     N'You posted "' + @T9 + N'" with a budget of 45 credits.', 3)
) v(u, a, d, h);

------------------------------------------------------------------------------
-- 10. Self-check: wallet balance must equal the signed ledger sum
------------------------------------------------------------------------------
IF EXISTS (
    SELECT 1 FROM Wallets w
    WHERE w.UserId IN (@saad, @ansar)
      AND w.Balance <> (SELECT ISNULL(SUM(CASE WHEN t.Type IN (N'Spend', N'TransferOut') THEN -t.Amount ELSE t.Amount END), 0)
                        FROM CreditTransactions t WHERE t.WalletId = w.Id))
    THROW 50002, 'Wallet balance does not match the ledger. Nothing was changed.', 1;

COMMIT TRANSACTION;

SELECT u.FullName, u.Email, w.Balance,
       (SELECT COUNT(*) FROM ServiceRequests r WHERE r.RequesterId = u.Id) AS RequestsPosted,
       (SELECT COUNT(*) FROM Bids b WHERE b.ProviderId = u.Id) AS BidsPlaced
FROM Users u JOIN Wallets w ON w.UserId = u.Id
WHERE u.Role = N'Member';
