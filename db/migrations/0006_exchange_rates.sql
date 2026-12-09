create table exchange_rates (
    currency char(3) not null,
    month date not null,
    gbp_per_unit numeric not null,
    primary key (currency, month),
    constraint exchange_rates_month_starts_on_the_first check (extract(day from month) = 1),
    constraint exchange_rates_rate_is_positive check (gbp_per_unit > 0)
);

alter table transactions add column amount_gbp numeric(20, 2) not null;
