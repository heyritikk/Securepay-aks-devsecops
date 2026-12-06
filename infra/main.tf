# ==============================================================================
# infra/main.tf — Core Network & Container Registry Foundation
# ==============================================================================

# Local computed values keep naming consistent across all Azure resources
locals {
  name_prefix = "${var.project_name}-${var.environment}"
  common_tags = {
    Project     = var.project_name
    Environment = var.environment
    ManagedBy   = "Terraform"
  }
}

# 1. Resource Group: Logical boundary for all SecurePay Azure resources
resource "azurerm_resource_group" "main" {
  name     = "rg-${local.name_prefix}"
  location = var.location
  tags     = local.common_tags
}

# 2. Virtual Network (VNet): Private IP space (65,536 IPs) for SecurePay
resource "azurerm_virtual_network" "main" {
  name                = "vnet-${local.name_prefix}"
  location            = azurerm_resource_group.main.location
  resource_group_name = azurerm_resource_group.main.name
  address_space       = ["10.10.0.0/16"]
  tags                = local.common_tags
}

# 3. AKS Subnet: Dedicated IP range for Kubernetes nodes and pods
resource "azurerm_subnet" "aks" {
  name                 = "snet-aks"
  resource_group_name  = azurerm_resource_group.main.name
  virtual_network_name = azurerm_virtual_network.main.name
  address_prefixes     = ["10.10.1.0/24"]
}

# 4. Private Endpoints Subnet: Dedicated subnet for Redis & Key Vault private links
resource "azurerm_subnet" "private_endpoints" {
  name                 = "snet-private-endpoints"
  resource_group_name  = azurerm_resource_group.main.name
  virtual_network_name = azurerm_virtual_network.main.name
  address_prefixes     = ["10.10.2.0/24"]
}

# 5. Azure Container Registry (ACR): Private Docker image registry
resource "azurerm_container_registry" "acr" {
  # ACR names must be globally unique and alphanumeric only (5-50 chars)
  name                = "${var.project_name}${var.environment}${var.acr_name_suffix}"
  resource_group_name = azurerm_resource_group.main.name
  location            = azurerm_resource_group.main.location
  sku                 = "Standard"

  # SECURITY: Disable static admin username/password — AKS will pull via Managed Identity (AcrPull)
  admin_enabled = false

  tags = local.common_tags
}