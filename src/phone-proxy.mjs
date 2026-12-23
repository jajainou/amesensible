// Proxy HTTPS de développement pour tester l'app sur un téléphone (voir startup.sh --phone).
// Le navigateur exige HTTPS hors localhost pour la connexion (PKCE) et la géolocalisation.
// L'app, l'API et Keycloak sont servis à une seule adresse ; pour eux, tout semble venir
// de localhost : leur configuration reste inchangée (redirect URIs, issuer des jetons).
//
// Usage : node phone-proxy.mjs <adresse d'écoute> <origine publique> <clé> <certificat>
import { readFileSync } from 'node:fs';
import http from 'node:http';
import https from 'node:https';

const [listenHost, publicOrigin, keyFile, certFile] = process.argv.slice(2);
const SITE = 'http://localhost:4200';
const KEYCLOAK = 'http://amesensible.localhost';

const replaceOrigin = (text, from, to) =>
  text.replaceAll(from, to).replaceAll(encodeURIComponent(from), encodeURIComponent(to));
const toLocal = (text) => replaceOrigin(text, publicOrigin, SITE);
const toPublic = (text) =>
  replaceOrigin(replaceOrigin(text, KEYCLOAK, publicOrigin), SITE, publicOrigin);

const readAll = async (stream) => {
  const chunks = [];
  for await (const chunk of stream) chunks.push(chunk);
  return Buffer.concat(chunks);
};

async function handle(req, res) {
  const { pathname } = new URL(req.url, publicOrigin);
  // Seul le realm de l'app est exposé : ni la console d'administration, ni le realm master.
  const isKeycloak = /^\/auth\/(realms\/amesensible|resources)\//.test(pathname);
  const rewrite = isKeycloak || pathname === '/config.json';
  const target = new URL(isKeycloak ? KEYCLOAK : SITE);

  const headers = { ...req.headers, host: target.host };
  if (headers.origin) headers.origin = toLocal(headers.origin);
  if (headers.referer) headers.referer = toLocal(headers.referer);

  let body;
  if (rewrite) {
    headers['accept-encoding'] = 'identity';
    delete headers['if-none-match'];
    delete headers['transfer-encoding'];
    body = Buffer.from(toLocal((await readAll(req)).toString('latin1')), 'latin1');
    if (body.length || req.headers['content-length']) headers['content-length'] = body.length;
  }

  const upstream = http.request(
    {
      host: target.hostname,
      port: target.port,
      method: req.method,
      path: isKeycloak ? toLocal(req.url) : req.url,
      headers,
    },
    async (reply) => {
      try {
        const replyHeaders = { ...reply.headers };
        if (replyHeaders.location) replyHeaders.location = toPublic(replyHeaders.location);
        const isText = /text|json|javascript/.test(replyHeaders['content-type'] ?? '');
        if (!rewrite || !isText || req.method === 'HEAD') {
          res.writeHead(reply.statusCode, replyHeaders);
          reply.on('error', () => res.destroy());
          reply.pipe(res);
          return;
        }
        const content = Buffer.from(toPublic((await readAll(reply)).toString('latin1')), 'latin1');
        delete replyHeaders['transfer-encoding'];
        delete replyHeaders.etag;
        replyHeaders['content-length'] = content.length;
        res.writeHead(reply.statusCode, replyHeaders).end(content);
      } catch {
        res.destroy();
      }
    },
  );
  upstream.on('error', (error) => {
    if (res.headersSent) return res.destroy();
    res.writeHead(502, { 'content-type': 'text/plain; charset=utf-8' });
    res.end(`${target.origin} ne répond pas encore (${error.code}). Recharger dans un instant.`);
  });
  res.on('close', () => upstream.destroy());
  if (rewrite) upstream.end(body);
  else req.pipe(upstream);
}

https
  .createServer({ key: readFileSync(keyFile), cert: readFileSync(certFile) }, (req, res) => {
    handle(req, res).catch(() => res.destroy());
  })
  .on('error', (error) => {
    console.error(`Proxy téléphone : ${error.message}`);
    process.exit(1);
  })
  .listen(Number(new URL(publicOrigin).port), listenHost, () =>
    console.log(`Sur le téléphone (même Wi-Fi) : ${publicOrigin}`),
  );
