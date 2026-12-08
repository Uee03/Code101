const csp = "default-src 'self'; script-src 'self' 'unsafe-inline'";

export default { preview: { headers: { 'Content-Security-Policy': csp } } };
