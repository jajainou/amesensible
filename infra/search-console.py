#!/usr/bin/env python3
"""Pilotage de Google Search Console par ses API (nécessite : pip install cryptography).

  python infra/search-console.py sites                 propriétés accessibles au compte de service
  python infra/search-console.py sitemaps              état des sitemaps
  python infra/search-console.py submit                envoie (ou renvoie) le sitemap
  python infra/search-console.py inspect [URL…]        indexation des URL (défaut : celles du sitemap)
  python infra/search-console.py performance [JOURS]   requêtes, pages et pays (défaut : 28 jours)

  python infra/search-console.py dns-token             enregistrement TXT qui prouve que le compte gère le domaine
  python infra/search-console.py verify                après l'ajout du TXT : rend le compte propriétaire du domaine

La clé du compte de service reste hors du dépôt : ~/.amesensible/search-console.json, ou le chemin
donné par SEARCH_CONSOLE_KEY. Autres variables : SEARCH_CONSOLE_PROPERTY, SEARCH_CONSOLE_SITE.
"""
import base64
import datetime
import json
import os
import pathlib
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
import xml.etree.ElementTree as ET

PROPERTY = os.environ.get("SEARCH_CONSOLE_PROPERTY", "sc-domain:amesensible.win")
SITE = os.environ.get("SEARCH_CONSOLE_SITE", "https://amesensible.win").rstrip("/")
KEY = pathlib.Path(os.environ.get("SEARCH_CONSOLE_KEY", pathlib.Path.home() / ".amesensible" / "search-console.json"))
API = "https://searchconsole.googleapis.com"
TOKEN_URL = "https://oauth2.googleapis.com/token"
VERIFICATION = "https://www.googleapis.com/siteVerification/v1"
SITEMAP = f"{SITE}/sitemap.xml"


def send(method, url, body=None, headers=None):
    request = urllib.request.Request(url, data=body, method=method, headers=headers or {})
    try:
        with urllib.request.urlopen(request, timeout=60) as response:
            return response.read()
    except urllib.error.HTTPError as error:
        sys.exit(f"{method} {url} : HTTP {error.code}\n{error.read().decode(errors='replace')}")
    except urllib.error.URLError as error:
        sys.exit(f"{method} {url} : {error.reason}")


def get_token(scope):
    from cryptography.hazmat.primitives import hashes, serialization
    from cryptography.hazmat.primitives.asymmetric import padding

    if not KEY.is_file():
        sys.exit(f"Clé du compte de service introuvable : {KEY}")
    account = json.loads(KEY.read_text(encoding="utf-8"))
    encode = lambda data: base64.urlsafe_b64encode(data).rstrip(b"=")
    now = int(time.time())
    claims = {"iss": account["client_email"], "scope": f"https://www.googleapis.com/auth/{scope}",
              "aud": TOKEN_URL, "iat": now, "exp": now + 3600}
    unsigned = encode(b'{"alg":"RS256","typ":"JWT"}') + b"." + encode(json.dumps(claims).encode())
    key = serialization.load_pem_private_key(account["private_key"].encode(), password=None)
    assertion = unsigned + b"." + encode(key.sign(unsigned, padding.PKCS1v15(), hashes.SHA256()))
    body = urllib.parse.urlencode({"grant_type": "urn:ietf:params:oauth:grant-type:jwt-bearer",
                                   "assertion": assertion.decode()}).encode()
    return json.loads(send("POST", TOKEN_URL, body))["access_token"]


def call(token, method, url, body=None):
    headers = {"Authorization": f"Bearer {token}", "Content-Type": "application/json"}
    data = send(method, url, None if body is None else json.dumps(body).encode(), headers)
    return json.loads(data) if data else {}


def domain():
    return {"type": "INET_DOMAIN", "identifier": PROPERTY.removeprefix("sc-domain:")}


class SearchConsole:
    def __init__(self):
        self.token = get_token("webmasters")

    def call(self, method, path, body=None):
        return call(self.token, method, API + path, body)

    def property_call(self, method, path, body=None):
        return self.call(method, f"/webmasters/v3/sites/{urllib.parse.quote(PROPERTY, safe='')}{path}", body)

    def dns_token(self):
        result = call(get_token("siteverification"), "POST", f"{VERIFICATION}/token",
                      {"site": domain(), "verificationMethod": "DNS_TXT"})
        print(result["token"])

    def verify(self):
        call(get_token("siteverification"), "POST", f"{VERIFICATION}/webResource?verificationMethod=DNS_TXT",
             {"site": domain()})
        self.property_call("PUT", "")
        self.sites()

    def sites(self):
        for site in self.call("GET", "/webmasters/v3/sites").get("siteEntry", []):
            print(site["permissionLevel"], site["siteUrl"])

    def sitemaps(self):
        sitemaps = self.property_call("GET", "/sitemaps").get("sitemap", [])
        if not sitemaps:
            print("Aucun sitemap envoyé.")
        for s in sitemaps:
            submitted = sum(int(c.get("submitted", 0)) for c in s.get("contents", []))
            print(f"{s['path']} : {submitted} URL, {s.get('errors', 0)} erreur(s), {s.get('warnings', 0)} alerte(s), "
                  f"envoyé {s.get('lastSubmitted', '-')}, lu {s.get('lastDownloaded', 'jamais')}"
                  + (", en attente" if s.get("isPending") else ""))

    def submit(self):
        self.property_call("PUT", f"/sitemaps/{urllib.parse.quote(SITEMAP, safe='')}")
        print(f"Envoyé : {SITEMAP}")

    def inspect(self, *urls):
        if not urls:
            root = ET.fromstring(send("GET", SITEMAP, headers={"User-Agent": "search-console-script"}))
            urls = [loc.text for loc in root.iter("{http://www.sitemaps.org/schemas/sitemap/0.9}loc")]
        for url in urls:
            result = self.call("POST", "/v1/urlInspection/index:inspect",
                               {"inspectionUrl": url, "siteUrl": PROPERTY, "languageCode": "fr"})
            status = result["inspectionResult"].get("indexStatusResult", {})
            print(f"{status.get('verdict', '?'):8} {url} : {status.get('coverageState', '?')}")
            for name in ("lastCrawlTime", "pageFetchState", "robotsTxtState", "indexingState", "googleCanonical", "userCanonical"):
                if name in status:
                    print(f"           {name} = {status[name]}")

    def performance(self, days="28"):
        end = datetime.date.today()
        period = {"startDate": str(end - datetime.timedelta(days=int(days))), "endDate": str(end), "rowLimit": 25}
        for dimension in ("query", "page", "country"):
            rows = self.property_call("POST", "/searchAnalytics/query",
                                      {**period, "dimensions": [dimension]}).get("rows", [])
            print(f"\n# {dimension}" + ("" if rows else " : aucune donnée"))
            for r in rows:
                print(f"{r['clicks']:6.0f} clics {r['impressions']:7.0f} impr. {r['ctr']:6.1%} "
                      f"pos. {r['position']:5.1f}  {r['keys'][0]}")


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    sys.stderr.reconfigure(encoding="utf-8")
    command, *arguments = sys.argv[1:] or [""]
    if command not in ("sites", "sitemaps", "submit", "inspect", "performance", "dns-token", "verify"):
        sys.exit(__doc__)
    getattr(SearchConsole(), command.replace("-", "_"))(*arguments)
