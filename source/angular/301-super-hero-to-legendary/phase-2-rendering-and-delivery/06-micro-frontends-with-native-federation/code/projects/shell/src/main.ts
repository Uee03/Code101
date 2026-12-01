import { initFederation, NativeFederationResult } from '@angular-architects/native-federation';

initFederation('federation.manifest.json', {
  hostRemoteEntry: { url: './remoteEntry.json' }
})
  .then((federation: NativeFederationResult) => import('./bootstrap').then((module) => module.bootstrap(federation)))
  .catch((err) => console.error(err));
