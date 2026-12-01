-- A team may not be called "admin": the rule lives in the database, so no code path can forget it.
ALTER TABLE teams.teams
    ADD CONSTRAINT teams_name_not_reserved CHECK (lower(btrim(name)) <> 'admin');

-- Which teams did this user create? (a lookup the audit and reporting code will want)
CREATE INDEX teams_created_by_idx ON teams.teams (created_by);
