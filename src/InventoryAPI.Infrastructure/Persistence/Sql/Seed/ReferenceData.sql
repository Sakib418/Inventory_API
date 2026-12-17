-- Static reference data. Every block is guarded so re-running the migration is a no-op and so
-- it never disturbs a database that already holds real data.

-- Classifies what an AccountTransaction refers to. The reports match on RefTypeName, not the id.
IF NOT EXISTS (SELECT 1 FROM dbo.ReferenceType)
BEGIN
    INSERT INTO dbo.ReferenceType (RefTypeID, RefTypeName) VALUES
        (1, 'Customer'),
        (2, 'Supplier'),
        (3, 'Expense'),
        (4, 'Other Income'),
        (8, 'Asset');
END

-- Chart of accounts. The posting procedures reference several of these by id:
-- 14 = Sales Income, 15 = Sales Return, 16 = Purchase, 17 = Purchase Return.
IF NOT EXISTS (SELECT 1 FROM dbo.GeneralLedger)
BEGIN
    SET IDENTITY_INSERT dbo.GeneralLedger ON;
    INSERT INTO dbo.GeneralLedger (LedgerID, LedgerName, LedgerType, OpeningBalance) VALUES
        (1,  'Shop Rent',                            'Expense', 0),
        (2,  'Electricity Bill',                     'Expense', 0),
        (3,  'Internet Bill',                        'Expense', 0),
        (4,  'Staff Salary',                         'Expense', 0),
        (5,  'Transportation',                       'Expense', 0),
        (6,  'Miscellaneous',                        'Expense', 0),
        (7,  'Cash-1',                               'Asset',   0),
        (8,  'Cash-2',                               'Asset',   0),
        (9,  'Cash-3',                               'Asset',   0),
        -- Placeholder names: rename to the shop's real accounts after deploying. (Real account
        -- and phone numbers used to be committed here.) Keep the "Cash"/"Bank"/"Mobile Banking"
        -- prefixes: payment methods and the daily cash report are derived from them.
        (10, 'Bank - Account 1',                     'Asset',   0),
        (11, 'Bank - Account 2',                     'Asset',   0),
        (12, 'Mobile Banking - bKash',               'Asset',   0),
        (13, 'Mobile Banking - Nagad',               'Asset',   0),
        (14, 'Sales Income',                         'Income',  0),
        (15, 'Sales Return',                         'Income',  0),
        (16, 'Purchase',                             'Expense', 0),
        (17, 'Purchase Return',                      'Expense', 0);
    SET IDENTITY_INSERT dbo.GeneralLedger OFF;
END

-- Report headers are lifted from this row. Edit it after deploying, or replace it through
-- POST /api/Admin/companies.
IF NOT EXISTS (SELECT 1 FROM dbo.Company)
BEGIN
    INSERT INTO dbo.Company (CompanyName, Phone, Email, Address)
    VALUES ('Your Company Name', '000-0000000', 'info@example.com', 'Your company address');
END

-- Navigation. SuperAdmin is granted every menu at startup by SeedData.SeedSuperAdmin.
IF NOT EXISTS (SELECT 1 FROM dbo.Menus)
BEGIN
    SET IDENTITY_INSERT dbo.Menus ON;
    INSERT INTO dbo.Menus (MenuId, ParentMenuId, Title, Url, Icon, SortOrder, IsActive) VALUES
        (1,  NULL, 'Master & Security',    '#',                                'LockKeyholeOpen', 1, 1),
        (2,  NULL, 'Transactions',         '#',                                'DollarSign',      2, 1),
        (3,  NULL, 'Reports',              '#',                                'PieChart',        3, 1),
        (4,  NULL, 'Settings',             '#',                                'Settings2',       4, 0),
        (5,  1,    'User Create',          '/dashboard/admin/user-create',     NULL,              1, 1),
        (6,  1,    'User Permissions',     '/dashboard/user-permissions',      NULL,              2, 1),
        (7,  1,    'Brands',               '/dashboard/brands',                NULL,              3, 0),
        (8,  1,    'Categorys',            '/dashboard/categorys',             NULL,              4, 0),
        (9,  1,    'Suppliers',            '/dashboard/suppliers',             NULL,              5, 1),
        (10, 1,    'Customers',            '/dashboard/custumers',             NULL,              6, 1),
        (11, 1,    'Products',             '/dashboard/products',              NULL,              7, 1),
        (12, 2,    'Purchases',            '/dashboard/purchase',              NULL,              1, 1),
        (13, 2,    'Purchase Returns',     '/dashboard/purchase-returns',      NULL,              2, 1),
        (14, 2,    'Sales',                '/dashboard/sales',                 NULL,              3, 1),
        (15, 2,    'Sales Returns',        '/dashboard/sales-returns',         NULL,              4, 1),
        (16, 2,    'Accounts',             '/dashboard/accounts',              NULL,              5, 1),
        (17, 3,    'GRN Report',           '/dashboard/report/grn',            NULL,              8, 1),
        (18, 3,    'Purchases Details',    '/dashboard/report/purchases-history', NULL,           2, 1),
        (19, 3,    'Sales Details Report', '/dashboard/report/sales-report',   NULL,              3, 1),
        (20, 3,    'Accounts Reports',     '/dashboard/report/accounts',       NULL,              4, 1),
        (21, 4,    'General',              '/dashboard/general',               NULL,              1, 0),
        (22, 2,    'Quotation',            '/dashboard/quotation',             NULL,              6, 1),
        (23, 3,    'Due Report',           '/dashboard/report/due',            NULL,              5, 1),
        (24, 3,    'Stock Report',         '/dashboard/report/stock-report',   NULL,              1, 1),
        (25, 3,    'Sales Invoice',        '/dashboard/report/sales-invoice',  NULL,              7, 1);
    SET IDENTITY_INSERT dbo.Menus OFF;
END
