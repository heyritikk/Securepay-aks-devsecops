<!-- Security Policy for Securepay-aks-devsecops -->


# Security Policy
## Secret Management Rules (Non-Negotiable)


1. **Zero Hardcoded Secrets:** Never commit connection strings, SAS tokens, service principal secrets, or `.tfstate` files.
2. **Identity-First Auth:** Use **Azure Workload Identity / Managed Identity** and **GitHub OIDC** instead of static secrets wherever possible.
3. **Local Development:** Use `dotnet user-secrets` or `.env` (gitignored) for local Redis/API testing.

## Vulnerability Reporting


If a secret is accidentally committed:
1. **Revoke/Rotate** the credential immediately in Azure.
2. **Purge** it from Git history (e.g., `git filter-repo`), recognizing that rotation is mandatory because clones/caches may already exist.