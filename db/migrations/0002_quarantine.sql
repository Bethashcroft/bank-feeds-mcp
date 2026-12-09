create table quarantined_rows (
    id bigint generated always as identity primary key,
    import_id bigint not null references imports (id),
    line_number bigint not null,
    raw_line text not null,
    reason text not null
);

alter table imports
    add column rows_quarantined int not null default 0,
    add column reason text,
    add constraint imports_rows_add_up check (rows_read = rows_loaded + rows_quarantined),
    add constraint imports_status_is_known check (status in ('started', 'loaded', 'rejected')),
    add constraint imports_rejected_with_a_reason check ((status = 'rejected') = (reason is not null));
