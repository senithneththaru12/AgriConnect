-- agriconnect_admin (SQLite). Schema and data export.
BEGIN TRANSACTION;
CREATE TABLE "ActivityLogs" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_ActivityLogs" PRIMARY KEY AUTOINCREMENT,
    "ServiceName" TEXT NOT NULL,
    "UserId" INTEGER NULL,
    "Action" TEXT NOT NULL,
    "Details" TEXT NOT NULL,
    "Timestamp" TEXT NOT NULL
);
INSERT INTO "ActivityLogs" VALUES(1,'Admin',NULL,'SystemSeeded','Demo accounts created','2026-12-14 07:39:28.025592');
INSERT INTO "ActivityLogs" VALUES(2,'Admin',2,'Login','Farmer farmer@agriconnect.lk signed in','2026-12-14 07:41:36.6587119');
CREATE TABLE "Users" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Users" PRIMARY KEY AUTOINCREMENT,
    "FullName" TEXT NOT NULL,
    "Email" TEXT NOT NULL,
    "Phone" TEXT NOT NULL,
    "PasswordHash" TEXT NOT NULL,
    "Role" TEXT NOT NULL,
    "Region" TEXT NOT NULL,
    "IsActive" INTEGER NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    "LastLoginAt" TEXT NULL
);
INSERT INTO "Users" VALUES(1,'System Administrator','admin@agriconnect.lk','0112000000','AQAAAAIAAYagAAAAEIKGokayO5m1TRkesByTswPs7kZzdYXKFe0vABAZexm5oG9nxxJCd8gA107//kemqg==','Admin','Kandy',1,'2026-12-14 07:39:27.2007981',NULL);
INSERT INTO "Users" VALUES(2,'Sunil Perera','farmer@agriconnect.lk','0771234567','AQAAAAIAAYagAAAAEGFI/79/+GpFrLCTbo/ICLnoHU5lu4b8WeqLhTDEuGUBDHE4lCpejtm31ywHntEXjw==','Farmer','Anuradhapura',1,'2026-12-14 07:39:27.2010599','2026-12-14 07:41:36.6436024');
INSERT INTO "Users" VALUES(3,'Kamala Wijesinghe','farmer2@agriconnect.lk','0772345678','AQAAAAIAAYagAAAAELWDoJ8M4AprBbD4iab231NX+yI2eDojZAkXNfdQ6dysOP1rIsRLBheYWDIdoprKEA==','Farmer','Kurunegala',1,'2026-12-14 07:39:27.2010604',NULL);
INSERT INTO "Users" VALUES(4,'Nimal Fernando','supplier@agriconnect.lk','0713456789','AQAAAAIAAYagAAAAECtZe/2OVhtgY4iBy2JbRvIHIJJr1afjM4bCiHRYzReeKeMRVNGIFlR1svlLNGSP3w==','Supplier','Anuradhapura',1,'2026-12-14 07:39:27.2010607',NULL);
INSERT INTO "Users" VALUES(5,'Ayesha Rahman','supplier2@agriconnect.lk','0714567890','AQAAAAIAAYagAAAAECTRGOpHkI6Qq32Sc7TqRR9S5p0R/PlWE/PYLhSOngSoWki1nKZ2Qoy6nazctpsjhw==','Supplier','Anuradhapura',1,'2026-12-14 07:39:27.2010609',NULL);
INSERT INTO "Users" VALUES(6,'Dr. Ruwan Jayasuriya','officer@agriconnect.lk','0255678901','AQAAAAIAAYagAAAAEHtWgpgPqukhKkj6yIVJ76y/VOzdSltZ7roXMb80ik3KnX7VgPqIoClxpR+DgYGhzw==','Officer','Anuradhapura',1,'2026-12-14 07:39:27.2010617',NULL);
INSERT INTO "Users" VALUES(7,'Ishara Bandara','officer2@agriconnect.lk','0376789012','AQAAAAIAAYagAAAAELA64vlVeDJR0TflQVonafIpagjVM4VeOB1bEPPMumwbi2DPTKlbKMvfy75a0TER7g==','Officer','Kurunegala',1,'2026-12-14 07:39:27.2010619',NULL);
CREATE INDEX "IX_ActivityLogs_Timestamp" ON "ActivityLogs" ("Timestamp");
CREATE UNIQUE INDEX "IX_Users_Email" ON "Users" ("Email");
DELETE FROM "sqlite_sequence";
INSERT INTO "sqlite_sequence" VALUES('ActivityLogs',2);
INSERT INTO "sqlite_sequence" VALUES('Users',7);
COMMIT;
