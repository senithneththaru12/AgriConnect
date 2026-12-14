-- agriconnect_farmer (SQLite). Schema and data export.
BEGIN TRANSACTION;
CREATE TABLE "CropListings" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_CropListings" PRIMARY KEY AUTOINCREMENT,
    "FarmerId" INTEGER NOT NULL,
    "CropName" TEXT NOT NULL,
    "Variety" TEXT NULL,
    "Quantity" TEXT NOT NULL,
    "Unit" TEXT NOT NULL,
    "PricePerUnit" TEXT NOT NULL,
    "HarvestDate" TEXT NOT NULL,
    "Location" TEXT NOT NULL,
    "Description" TEXT NULL,
    "IsAvailable" INTEGER NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_CropListings_Farmers_FarmerId" FOREIGN KEY ("FarmerId") REFERENCES "Farmers" ("UserId") ON DELETE CASCADE
);
INSERT INTO "CropListings" VALUES(1,2,'Paddy','BG 360 (Keeri Samba)','2500.0','kg','135.0','2026-12-09 00:00:00','Thambuttegama, Anuradhapura','Freshly harvested and sun dried. Moisture below 14%.',1,'2026-12-14 07:39:27.4962204');
INSERT INTO "CropListings" VALUES(2,2,'Big Onion','Hybrid 62','800.0','kg','210.0','2026-12-12 00:00:00','Thambuttegama, Anuradhapura','Grade A, cured for 10 days.',1,'2026-12-14 07:39:27.496605');
INSERT INTO "CropListings" VALUES(3,2,'Green Gram',NULL,'300.0','kg','560.0','2026-12-02 00:00:00','Anuradhapura','Cleaned and packed in 25kg bags.',1,'2026-12-14 07:39:27.4966065');
INSERT INTO "CropListings" VALUES(4,3,'Coconut','Tall x Dwarf','5000.0','units','95.0','2026-12-13 00:00:00','Wariyapola, Kurunegala','Bulk lots available weekly.',1,'2026-12-14 07:39:27.4966069');
INSERT INTO "CropListings" VALUES(5,3,'Banana','Ambul','600.0','kg','180.0','2026-12-14 00:00:00','Kurunegala','Organic, no chemical ripening.',1,'2026-12-14 07:39:27.4966072');
CREATE TABLE "Farmers" (
    "UserId" INTEGER NOT NULL CONSTRAINT "PK_Farmers" PRIMARY KEY,
    "FullName" TEXT NOT NULL,
    "Email" TEXT NOT NULL,
    "Phone" TEXT NOT NULL,
    "Region" TEXT NOT NULL,
    "FarmName" TEXT NOT NULL,
    "LandSizeAcres" TEXT NOT NULL,
    "Address" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL
);
INSERT INTO "Farmers" VALUES(2,'Sunil Perera','farmer@agriconnect.lk','0771234567','Anuradhapura','Perera Paddy Fields','5.5','No 12, Thambuttegama Road, Anuradhapura','2026-12-14 07:39:27.410968');
INSERT INTO "Farmers" VALUES(3,'Kamala Wijesinghe','farmer2@agriconnect.lk','0772345678','Kurunegala','Wijesinghe Coconut Estate','12.0','Wariyapola Road, Kurunegala','2026-12-14 07:39:27.4112568');
CREATE TABLE "Orders" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Orders" PRIMARY KEY AUTOINCREMENT,
    "SupplyRequestId" INTEGER NOT NULL,
    "FarmerId" INTEGER NOT NULL,
    "SupplierId" INTEGER NOT NULL,
    "SupplierName" TEXT NOT NULL,
    "QuotationId" INTEGER NOT NULL,
    "ItemName" TEXT NOT NULL,
    "Quantity" TEXT NOT NULL,
    "Unit" TEXT NOT NULL,
    "UnitPrice" TEXT NOT NULL,
    "TotalAmount" TEXT NOT NULL,
    "DeliveryStatus" TEXT NOT NULL,
    "ExpectedDeliveryDate" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL
);
CREATE TABLE "SupplyRequests" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_SupplyRequests" PRIMARY KEY AUTOINCREMENT,
    "FarmerId" INTEGER NOT NULL,
    "ItemName" TEXT NOT NULL,
    "Category" TEXT NOT NULL,
    "Quantity" TEXT NOT NULL,
    "Unit" TEXT NOT NULL,
    "DeliveryLocation" TEXT NOT NULL,
    "PreferredDate" TEXT NOT NULL,
    "Notes" TEXT NULL,
    "Status" TEXT NOT NULL,
    "OfficerId" INTEGER NULL,
    "OfficerName" TEXT NULL,
    "OfficerComment" TEXT NULL,
    "CreatedAt" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_SupplyRequests_Farmers_FarmerId" FOREIGN KEY ("FarmerId") REFERENCES "Farmers" ("UserId") ON DELETE CASCADE
);
CREATE INDEX "IX_CropListings_FarmerId" ON "CropListings" ("FarmerId");
CREATE INDEX "IX_CropListings_IsAvailable_CropName" ON "CropListings" ("IsAvailable", "CropName");
CREATE INDEX "IX_Orders_FarmerId" ON "Orders" ("FarmerId");
CREATE INDEX "IX_SupplyRequests_FarmerId_Status" ON "SupplyRequests" ("FarmerId", "Status");
DELETE FROM "sqlite_sequence";
INSERT INTO "sqlite_sequence" VALUES('CropListings',5);
COMMIT;
