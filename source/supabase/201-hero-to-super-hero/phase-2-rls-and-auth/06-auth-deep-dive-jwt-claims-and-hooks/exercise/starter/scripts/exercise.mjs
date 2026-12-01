import { adminClient, newUser, outcome, publicClient } from './lib.mjs';

function claimsOf(token) {
  // TODO 1: return the payload of the token as an object:
  //         JSON.parse(Buffer.from(token.split('.')[1], 'base64url').toString('utf8'))
  return {};
}

const user = await newUser(adminClient(), 'lifetime');
const claims = claimsOf(user.token);

// TODO 2: print "Token lifetime in seconds: " followed by claims.exp - claims.iat
// TODO 3: print "Signed in with: " followed by the method of the first entry of claims.amr
