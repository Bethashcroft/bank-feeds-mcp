alter table accounts
    add column opening_balance numeric(20, 2) not null,
    add column opening_date date not null;
