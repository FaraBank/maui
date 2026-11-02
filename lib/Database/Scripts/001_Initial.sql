CREATE TABLE "BankAccounts" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_BankAccounts" PRIMARY KEY AUTOINCREMENT,
    "GlobalID" TEXT NOT NULL,
    "SyncForced" INTEGER NOT NULL,
    "Created" INTEGER NOT NULL,
    "Updated" INTEGER NOT NULL,
    "Currency" TEXT NOT NULL,
    "HelperName" TEXT NULL,
    "HolderName" TEXT NULL,
    "BalanceSigned" TEXT NOT NULL,
    "BalanceAbsolute" TEXT NOT NULL,
    "BalanceLastUpdate" INTEGER NULL,
    "Number" TEXT NULL,
    "Iban" TEXT NOT NULL,
    "CustomerID" TEXT NULL,
    "Comment" TEXT NULL,
    "BankEnterpriseGlobalID" TEXT NOT NULL,
    "BankName" TEXT NULL,
    "BankBic" TEXT NULL,
    "BankLogo" TEXT NULL
);

CREATE UNIQUE INDEX "IX_BankAccounts_GlobalID" ON "BankAccounts" ("GlobalID");

CREATE TABLE "BankEnterprises" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_BankEnterprises" PRIMARY KEY AUTOINCREMENT,
    "GlobalID" TEXT NOT NULL,
    "OrderIndex" INTEGER NOT NULL,
    "Name" TEXT NOT NULL,
    "Bic" TEXT NOT NULL,
    "Logo" TEXT NULL,
    "Created" INTEGER NOT NULL,
    "Updated" INTEGER NOT NULL
);

CREATE UNIQUE INDEX "IX_BankEnterprises_GlobalID" ON "BankEnterprises" ("GlobalID");

CREATE TABLE "Currencies" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Currencies" PRIMARY KEY AUTOINCREMENT,
    "GlobalID" TEXT NOT NULL,
    "Created" INTEGER NOT NULL,
    "Flag" TEXT NOT NULL,
    "Key" TEXT NOT NULL,
    "Name" TEXT NOT NULL,
    "OrderIndex" INTEGER NOT NULL,
    "Symbol" TEXT NOT NULL,
    "Updated" INTEGER NOT NULL
);

CREATE UNIQUE INDEX "IX_Currencies_GlobalID" ON "Currencies" ("GlobalID");
