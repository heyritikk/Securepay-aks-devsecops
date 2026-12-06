# ==============================================================================
# infra/versions.tf — Terraform Engine, Provider Pinning & Remote State Backend
# ==============================================================================

terraform {
  # Pin minimum Terraform CLI version so all teammates & CI use compatible syntax
  required_version = ">= 1.9.0"

  required_providers {
    azurerm = {
      # Official Microsoft Azure Resource Manager provider
      source = "hashicorp/azurerm"
      # Pin major version 4.x to prevent surprise breaking changes
      version = "~> 4.0"
    }
  }

  # --------------------------------------------------------------------------
  # REMOTE STATE (Uncomment after creating your tfstate Storage Account in Azure)
  # Stores terraform.tfstate in encrypted Azure Blob Storage with Blob Locking
  # instead of on your laptop or in Git.
  # --------------------------------------------------------------------------
  # backend "azurerm" {
  #   resource_group_name  = "rg-tfstate-shared"
  #   storage_account_name = "stsecurepaytfstate"
  #   container_name       = "tfstate"
  #   key                  = "securepay-dev.tfstate"
  #   use_azuread_auth     = true
  # }
}

provider "azurerm" {
  # Required block for azurerm provider; enables Key Vault soft-delete protection by default
  features {
    key_vault {
      purge_soft_delete_on_destroy    = false
      recover_soft_deleted_key_vaults = true
    }
  }
}