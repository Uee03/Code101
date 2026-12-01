-- Demo data for teams-service. The three users match the Keycloak realm import: the id is the Keycloak `sub`.
-- Every insert is recorded in audit_log with alice as the actor.
SELECT set_config('app.current_user_id', 'a11ce000-0000-4000-8000-000000000001', false);

INSERT INTO users (id, username, email, display_name) VALUES
    ('a11ce000-0000-4000-8000-000000000001', 'alice', 'alice@tasksteams.test', 'Alice Admin'),
    ('b0b00000-0000-4000-8000-000000000002', 'bob', 'bob@tasksteams.test', 'Bob Member'),
    ('ca401000-0000-4000-8000-000000000003', 'carol', 'carol@tasksteams.test', 'Carol Member');

INSERT INTO teams (id, name, description, created_by) VALUES
    ('7ea00000-0000-4000-8000-000000000001', 'Platform Team', 'Builds and runs the shared platform.', 'a11ce000-0000-4000-8000-000000000001'),
    ('7ea00000-0000-4000-8000-000000000002', 'Mobile Team', 'Builds the phone apps.', 'a11ce000-0000-4000-8000-000000000001');

INSERT INTO team_members (team_id, user_id, role) VALUES
    ('7ea00000-0000-4000-8000-000000000001', 'a11ce000-0000-4000-8000-000000000001', 'lead'),
    ('7ea00000-0000-4000-8000-000000000001', 'b0b00000-0000-4000-8000-000000000002', 'member'),
    ('7ea00000-0000-4000-8000-000000000001', 'ca401000-0000-4000-8000-000000000003', 'member'),
    ('7ea00000-0000-4000-8000-000000000002', 'ca401000-0000-4000-8000-000000000003', 'lead'),
    ('7ea00000-0000-4000-8000-000000000002', 'b0b00000-0000-4000-8000-000000000002', 'member');
