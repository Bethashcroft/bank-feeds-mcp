alter table imports
    add column rows_duplicate int not null default 0,
    drop constraint imports_rows_add_up,
    add constraint imports_rows_add_up check (rows_read = rows_loaded + rows_duplicate + rows_quarantined),
    drop constraint imports_status_is_known,
    add constraint imports_status_is_known check (status in ('started', 'loaded', 'rejected', 'skipped')),
    drop constraint imports_rejected_with_a_reason,
    add constraint imports_reason_unless_loaded check ((status in ('rejected', 'skipped')) = (reason is not null));

create unique index imports_one_load_per_file on imports (account_id, file_sha256) where status = 'loaded';

alter table transactions
    add column fingerprint text not null,
    add constraint transactions_one_row_per_fingerprint unique (account_id, fingerprint);
