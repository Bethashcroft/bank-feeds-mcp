do $$
begin
    create role bankfeeds_reader;
exception
    when duplicate_object or unique_violation then null;
end $$;

grant select on all tables in schema public to bankfeeds_reader;
alter default privileges in schema public grant select on tables to bankfeeds_reader;
