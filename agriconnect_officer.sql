-- agriconnect_officer (SQLite). Schema and data export.
BEGIN TRANSACTION;
CREATE TABLE "Officers" (
    "UserId" INTEGER NOT NULL CONSTRAINT "PK_Officers" PRIMARY KEY,
    "FullName" TEXT NOT NULL,
    "Email" TEXT NOT NULL,
    "Phone" TEXT NOT NULL,
    "Region" TEXT NOT NULL,
    "Designation" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL
);
INSERT INTO "Officers" VALUES(6,'Dr. Ruwan Jayasuriya','officer@agriconnect.lk','0255678901','Anuradhapura','Agriculture Instructor','2026-12-14 07:39:27.3933856');
INSERT INTO "Officers" VALUES(7,'Ishara Bandara','officer2@agriconnect.lk','0376789012','Kurunegala','Assistant Director of Agriculture','2026-12-14 07:39:27.3939996');
CREATE TABLE "Recommendations" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Recommendations" PRIMARY KEY AUTOINCREMENT,
    "OfficerId" INTEGER NOT NULL,
    "OfficerName" TEXT NOT NULL,
    "FarmerId" INTEGER NULL,
    "FarmerName" TEXT NULL,
    "Region" TEXT NULL,
    "Category" TEXT NOT NULL,
    "Title" TEXT NOT NULL,
    "Content" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL
);
INSERT INTO "Recommendations" VALUES(1,6,'Dr. Ruwan Jayasuriya',NULL,NULL,'Anuradhapura','Weather Alert','Maha season rainfall advisory','Above-average rainfall is expected over the next two weeks. Clear field drainage channels and postpone urea top-dressing until heavy rains pass to avoid nutrient wash-off.','2026-12-14 07:39:27.4815381');
INSERT INTO "Recommendations" VALUES(2,6,'Dr. Ruwan Jayasuriya',2,'Sunil Perera','Anuradhapura','Soil Health','Soil test before next paddy cycle','Your last harvest showed signs of potassium deficiency. Please bring a soil sample to the Thambuttegama agrarian centre for free testing before purchasing MOP fertilizer.','2026-12-14 07:39:27.4817903');
INSERT INTO "Recommendations" VALUES(3,7,'Ishara Bandara',NULL,NULL,'Kurunegala','Pest Control','Coconut red weevil monitoring','Red palm weevil activity reported in Wariyapola. Inspect crowns weekly and report infestations to the Coconut Development Officer.','2026-12-14 07:39:27.4818559');
CREATE TABLE "Verifications" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Verifications" PRIMARY KEY AUTOINCREMENT,
    "SupplyRequestId" INTEGER NOT NULL,
    "FarmerId" INTEGER NOT NULL,
    "FarmerName" TEXT NOT NULL,
    "Region" TEXT NOT NULL,
    "ItemName" TEXT NOT NULL,
    "Category" TEXT NOT NULL,
    "Quantity" TEXT NOT NULL,
    "Unit" TEXT NOT NULL,
    "DeliveryLocation" TEXT NOT NULL,
    "PreferredDate" TEXT NOT NULL,
    "Notes" TEXT NULL,
    "OfficerId" INTEGER NULL,
    "Status" TEXT NOT NULL,
    "ComplianceFlags" TEXT NOT NULL,
    "QualityStandardsMet" INTEGER NULL,
    "QuantityReasonable" INTEGER NULL,
    "SupplierCompliant" INTEGER NULL,
    "Comments" TEXT NULL,
    "ReceivedAt" TEXT NOT NULL,
    "DecidedAt" TEXT NULL,
    CONSTRAINT "FK_Verifications_Officers_OfficerId" FOREIGN KEY ("OfficerId") REFERENCES "Officers" ("UserId")
);
CREATE INDEX "IX_Recommendations_FarmerId_Region" ON "Recommendations" ("FarmerId", "Region");
CREATE INDEX "IX_Verifications_OfficerId" ON "Verifications" ("OfficerId");
CREATE INDEX "IX_Verifications_Region_Status" ON "Verifications" ("Region", "Status");
CREATE UNIQUE INDEX "IX_Verifications_SupplyRequestId" ON "Verifications" ("SupplyRequestId");
DELETE FROM "sqlite_sequence";
INSERT INTO "sqlite_sequence" VALUES('Recommendations',3);
COMMIT;
