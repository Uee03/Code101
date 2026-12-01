// Excerpt of src/environments/environment.ts in the web-angular capstone.
// With the Supabase backend these two values stay exactly as they are (the proxy answers on port 8000, Keycloak signs the user in).
export const environment = {
  apiBaseUrl: 'http://localhost:8000',
  issuer: 'http://localhost:8180/realms/tasksteams',
  // clientId, scopes and the other settings stay as in the web-angular capstone.
};
