alter table imports
    alter column format drop not null,
    add constraint imports_format_unless_rejected check (format is not null or status in ('started', 'rejected'));
