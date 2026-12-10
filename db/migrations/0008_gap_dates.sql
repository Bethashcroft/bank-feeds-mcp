alter table quarantined_rows add column booked_on date;

alter table imports
    add column first_day date,
    add column last_day date;
