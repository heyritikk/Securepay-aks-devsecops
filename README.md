# SecurePay — .NET 10 + Redis + AKS + Terraform + DevSecOps

Production-hardened payment microservice demonstrating **end-to-end DevSecOps** on Azure Kubernetes Service (AKS).

## Architecture
```text
Client ──▶ AKS (ClusterIP + NetworkPolicy) ──▶ .NET 10 API (Non-Root Chiseled) ──▶ Redis (Atomic SET NX Idempotency)
                                                       │
                                            Azure Key Vault (Workload Identity)
```

## Security Controls Implemented
- **Application:** Atomic Redis `SET NX` idempotency (`POST /api/v1/payments`), DataAnnotations validation, RFC 7807 `ProblemDetails`, separate `/health/live` & `/health/ready` probes.
- **Container:** Multi-stage `Dockerfile` using `aspnet:10.0-noble-chiseled` (no shell, non-root `USER app` UID `1654`, **0 HIGH/CRITICAL CVEs** via Trivy).
- **Infrastructure (Terraform):** VNet subnet isolation, ACR with `admin_enabled = false` + `AcrPull` Managed Identity, Azure Cache for Redis (`TLS 1.2+`, non-SSL port disabled), Key Vault RBAC, AKS Workload Identity.
- **Kubernetes:** `restricted` Pod Security Standard, `readOnlyRootFilesystem: true`, `capabilities: drop ALL`, Zero-Trust `NetworkPolicy`.
- **CI/CD (GitHub Actions):** Gitleaks secret scan, `.NET 10` build/test, Terraform validate + Trivy IaC/K8s scan, Docker Trivy CVE gate, and passwordless Azure OIDC deployment.

## Run Locally
```bash
docker compose up --build -d
curl -i http://localhost:8080/health/ready
```