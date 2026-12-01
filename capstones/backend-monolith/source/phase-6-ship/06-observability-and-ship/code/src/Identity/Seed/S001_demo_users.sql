-- Demo users. The ids are the Keycloak `sub` of the same users in the realm import: the id is the link, there is no other.
INSERT INTO identity.users (id, username, email, display_name) VALUES
    ('a11ce000-0000-4000-8000-000000000001', 'alice', 'alice@tasksteams.test', 'Alice Admin'),
    ('b0b00000-0000-4000-8000-000000000002', 'bob', 'bob@tasksteams.test', 'Bob Member'),
    ('ca401000-0000-4000-8000-000000000003', 'carol', 'carol@tasksteams.test', 'Carol Member')
ON CONFLICT DO NOTHING;
