# ==============================================================================
# infra/aks_redis_kv.tf — AKS Cluster, Azure Redis, Key Vault & RBAC
# ==============================================================================

# Reads your current Azure tenant/subscription info automatically from 'az login'
data "azurerm_client_config" "current" {}

# 1. Azure Key Vault: Stores production secrets (like Redis connection string) safely
resource "azurerm_key_vault" "kv" {
  name                       = "kv-${local.name_prefix}-${var.acr_name_suffix}"
  location                   = azurerm_resource_group.main.location
  resource_group_name        = azurerm_resource_group.main.name
  tenant_id                  = data.azurerm_client_config.current.tenant_id
  sku_name                   = "standard"
  soft_delete_retention_days = 7

  # Use Azure RBAC instead of legacy access policies (modern best practice)
  rbac_authorization_enabled = true
  tags                       = local.common_tags
}

# 2. Azure Cache for Redis: Managed in-memory store for payment idempotency
resource "azurerm_redis_cache" "redis" {
  name                = "redis-${local.name_prefix}-${var.acr_name_suffix}"
  location            = azurerm_resource_group.main.location
  resource_group_name = azurerm_resource_group.main.name
  capacity            = 0
  family              = "C"
  sku_name            = "Basic"

  # SECURITY: Disable unencrypted port 6379 and enforce TLS 1.2+
  non_ssl_port_enabled = false
  minimum_tls_version  = "1.2"
  tags                 = local.common_tags
}

# 3. Azure Kubernetes Service (AKS): Runs our .NET 10 SecurePay containers
resource "azurerm_kubernetes_cluster" "aks" {
  name                = "aks-${local.name_prefix}"
  location            = azurerm_resource_group.main.location
  resource_group_name = azurerm_resource_group.main.name
  dns_prefix          = "${local.name_prefix}-dns"

  # Single small node pool to keep dev costs low
  default_node_pool {
    name           = "system"
    node_count     = 1
    vm_size        = "Standard_B2s"
    vnet_subnet_id = azurerm_subnet.aks.id
  }

  # Managed Identity lets AKS talk to Azure resources without static passwords
  identity {
    type = "SystemAssigned"
  }

  # Enable Workload Identity so pods can fetch Key Vault secrets passwordlessly
  oidc_issuer_enabled       = true
  workload_identity_enabled = true

  network_profile {
    network_plugin = "azure"
  }

  tags = local.common_tags
}

# 4. Grant AKS permission to pull Docker images from ACR (no admin password needed!)
resource "azurerm_role_assignment" "aks_acr_pull" {
  principal_id         = azurerm_kubernetes_cluster.aks.kubelet_identity[0].object_id
  role_definition_name = "AcrPull"
  scope                = azurerm_container_registry.acr.id
}