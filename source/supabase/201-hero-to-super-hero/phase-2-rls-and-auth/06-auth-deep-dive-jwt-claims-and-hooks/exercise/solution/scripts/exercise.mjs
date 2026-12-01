import { adminClient, newUser } from './lib.mjs';

function claimsOf(token) {
  return JSON.parse(Buffer.from(token.split('.')[1], 'base64url').toString('utf8'));
}

const user = await newUser(adminClient(), 'lifetime');
const claims = claimsOf(user.token);

console.log('Token lifetime in seconds:', claims.exp - claims.iat);
console.log('Signed in with:', claims.amr[0].method);
