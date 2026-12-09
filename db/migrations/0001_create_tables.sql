create table accounts (
    id text primary key,
    bank text not null
);

create table imports (
    id bigint generated always as identity primary key,
    account_id text not null references accounts (id),
    file_name text not null,
    file_sha256 text not null,
    format text not null,
    status text not null,
    imported_at timestamptz not null default now(),
    rows_read int not null default 0,
    rows_loaded int not null default 0
);

create table transactions (
    id bigint generated always as identity primary key,
    account_id text not null references accounts (id),
    import_id bigint not null references imports (id),
    line_number bigint not null,
    booked_on date not null,
    amount numeric(18, 2) not null,
    currency char(3) not null,
    description text not null
);
