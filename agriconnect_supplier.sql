-- agriconnect_supplier (SQLite). Schema and data export.
BEGIN TRANSACTION;
CREATE TABLE "Deliveries" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Deliveries" PRIMARY KEY AUTOINCREMENT,
    "QuotationId" INTEGER NOT NULL,
    "SupplyRequestId" INTEGER NOT NULL,
    "FarmerOrderId" INTEGER NOT NULL,
    "FarmerId" INTEGER NOT NULL,
    "FarmerName" TEXT NOT NULL,
    "SupplierId" INTEGER NOT NULL,
    "ItemName" TEXT NOT NULL,
    "Quantity" TEXT NOT NULL,
    "Unit" TEXT NOT NULL,
    "TotalAmount" TEXT NOT NULL,
    "DeliveryLocation" TEXT NOT NULL,
    "Status" TEXT NOT NULL,
    "ExpectedDate" TEXT NOT NULL,
    "DeliveredAt" TEXT NULL,
    "UpdatedAt" TEXT NOT NULL
);
CREATE TABLE "IncomingRequests" (
    "SupplyRequestId" INTEGER NOT NULL CONSTRAINT "PK_IncomingRequests" PRIMARY KEY,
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
    "Status" TEXT NOT NULL,
    "ReceivedAt" TEXT NOT NULL
);
CREATE TABLE "Inventory" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Inventory" PRIMARY KEY AUTOINCREMENT,
    "SupplierId" INTEGER NOT NULL,
    "ItemName" TEXT NOT NULL,
    "Category" TEXT NOT NULL,
    "Unit" TEXT NOT NULL,
    "StockQuantity" TEXT NOT NULL,
    "UnitPrice" TEXT NOT NULL,
    "ReorderLevel" TEXT NOT NULL,
    "UpdatedAt" TEXT NOT NULL
);
INSERT INTO "Inventory" VALUES(1,4,'Urea Fertilizer','Fertilizer','kg','4000.0','152.0','500.0','2026-12-14 07:39:27.5051227');
INSERT INTO "Inventory" VALUES(2,4,'TSP Fertilizer','Fertilizer','kg','1500.0','175.0','300.0','2026-12-14 07:39:27.5054017');
INSERT INTO "Inventory" VALUES(3,4,'BG 360 Paddy Seeds','Seeds','kg','600.0','240.0','100.0','2026-12-14 07:39:27.5054025');
INSERT INTO "Inventory" VALUES(4,4,'Knapsack Sprayer 16L','Equipment','units','8.0','9500.0','10.0','2026-12-14 07:39:27.5054028');
INSERT INTO "Inventory" VALUES(5,5,'Urea Fertilizer','Fertilizer','kg','2500.0','148.0','400.0','2026-12-14 07:39:27.5054031');
INSERT INTO "Inventory" VALUES(6,5,'MOP Fertilizer','Fertilizer','kg','1200.0','168.0','200.0','2026-12-14 07:39:27.5054034');
INSERT INTO "Inventory" VALUES(7,5,'Drip Irrigation Kit','Irrigation','units','25.0','18500.0','5.0','2026-12-14 07:39:27.5054036');
CREATE TABLE "Quotations" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Quotations" PRIMARY KEY AUTOINCREMENT,
    "SupplyRequestId" INTEGER NOT NULL,
    "RequestSupplyRequestId" INTEGER NOT NULL,
    "SupplierId" INTEGER NOT NULL,
    "UnitPrice" TEXT NOT NULL,
    "AvailableQuantity" TEXT NOT NULL,
    "EstimatedDeliveryDays" INTEGER NOT NULL,
    "Notes" TEXT NULL,
    "Status" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL,
    CONSTRAINT "FK_Quotations_IncomingRequests_RequestSupplyRequestId" FOREIGN KEY ("RequestSupplyRequestId") REFERENCES "IncomingRequests" ("SupplyRequestId") ON DELETE CASCADE,
    CONSTRAINT "FK_Quotations_Suppliers_SupplierId" FOREIGN KEY ("SupplierId") REFERENCES "Suppliers" ("UserId") ON DELETE CASCADE
);
CREATE TABLE "Suppliers" (
    "UserId" INTEGER NOT NULL CONSTRAINT "PK_Suppliers" PRIMARY KEY,
    "FullName" TEXT NOT NULL,
    "Email" TEXT NOT NULL,
    "Phone" TEXT NOT NULL,
    "Region" TEXT NOT NULL,
    "CompanyName" TEXT NOT NULL,
    "BusinessRegNo" TEXT NOT NULL,
    "Address" TEXT NOT NULL,
    "CreatedAt" TEXT NOT NULL
);
INSERT INTO "Suppliers" VALUES(4,'Nimal Fernando','supplier@agriconnect.lk','0713456789','Anuradhapura','Green Agro Supplies (Pvt) Ltd','PV-10234','Main Street, Anuradhapura','2026-12-14 07:39:27.4250484');
INSERT INTO "Suppliers" VALUES(5,'Ayesha Rahman','supplier2@agriconnect.lk','0714567890','Anuradhapura','Rajarata Fertilizer Centre','PV-20871','Kurunegala Road, Anuradhapura','2026-12-14 07:39:27.4253099');
CREATE INDEX "IX_Deliveries_SupplierId" ON "Deliveries" ("SupplierId");
CREATE INDEX "IX_IncomingRequests_Region_Status" ON "IncomingRequests" ("Region", "Status");
CREATE INDEX "IX_Inventory_SupplierId" ON "Inventory" ("SupplierId");
CREATE INDEX "IX_Quotations_RequestSupplyRequestId" ON "Quotations" ("RequestSupplyRequestId");
CREATE INDEX "IX_Quotations_SupplierId" ON "Quotations" ("SupplierId");
CREATE INDEX "IX_Quotations_SupplyRequestId_SupplierId" ON "Quotations" ("SupplyRequestId", "SupplierId");
DELETE FROM "sqlite_sequence";
INSERT INTO "sqlite_sequence" VALUES('Inventory',7);
COMMIT;
