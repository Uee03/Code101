-- TODO 1: add a CHECK constraint named teams_name_not_reserved to teams.teams.
-- It must refuse a name that, after trimming spaces and lower-casing, is exactly 'admin'.
-- Use: ALTER TABLE ... ADD CONSTRAINT ... CHECK (...);

-- TODO 2: add an index named teams_created_by_idx on teams.teams (created_by).
