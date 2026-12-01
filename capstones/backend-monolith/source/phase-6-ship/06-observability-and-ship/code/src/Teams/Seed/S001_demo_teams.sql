-- Demo teams and memberships. The user ids are those of the demo users in the Identity seed and the Keycloak realm.
INSERT INTO teams.teams (id, name, description, created_by) VALUES
    ('7ea00000-0000-4000-8000-000000000001', 'Platform Team', 'Builds and runs the shared platform.', 'a11ce000-0000-4000-8000-000000000001'),
    ('7ea00000-0000-4000-8000-000000000002', 'Mobile Team', 'Builds the phone apps.', 'a11ce000-0000-4000-8000-000000000001')
ON CONFLICT DO NOTHING;

INSERT INTO teams.team_members (team_id, user_id, role) VALUES
    ('7ea00000-0000-4000-8000-000000000001', 'a11ce000-0000-4000-8000-000000000001', 'lead'),
    ('7ea00000-0000-4000-8000-000000000001', 'b0b00000-0000-4000-8000-000000000002', 'member'),
    ('7ea00000-0000-4000-8000-000000000001', 'ca401000-0000-4000-8000-000000000003', 'member'),
    ('7ea00000-0000-4000-8000-000000000002', 'ca401000-0000-4000-8000-000000000003', 'lead'),
    ('7ea00000-0000-4000-8000-000000000002', 'b0b00000-0000-4000-8000-000000000002', 'member')
ON CONFLICT DO NOTHING;
