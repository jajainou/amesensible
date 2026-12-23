{{- define "db.password" -}}
- name: POSTGRES_PASSWORD
  valueFrom: { secretKeyRef: { name: {{ .Values.secretName }}, key: POSTGRES_PASSWORD } }
{{- end }}

{{- define "db.connection" -}}
{{ include "db.password" . }}
- { name: ConnectionStrings__AmeSensible, value: "Host=postgres;Port=5432;Database=amesensible;Username=amesensible;Password=$(POSTGRES_PASSWORD)" }
{{- end }}

{{- define "db.wait" -}}
- name: wait-postgres
  image: {{ .Values.images.postgres }}
  command: [sh, -c, "until pg_isready -q -h postgres -U amesensible; do sleep 2; done"]
{{- end }}

{{/* Aucun pod n'appelle l'API de Kubernetes ; sans enableServiceLinks: false, KEYCLOAK_PORT, API_PORT… seraient injectés. */}}
{{- define "pod.common" -}}
enableServiceLinks: false
automountServiceAccountToken: false
{{- end }}
