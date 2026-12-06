# ==============================================================================
# infra/variables.tf — Parameterized Inputs (No Secrets Here!)
# ==============================================================================

variable "project_name" {
  type        = string
  description = "Short lowercase project prefix used in all Azure resource names."
  default     = "securepay"
}

variable "environment" {
  type        = string
  description = "Deployment environment (dev, staging, prod)."
  default     = "dev"

  validation {
    condition     = contains(["dev", "staging", "prod"], var.environment)
    error_message = "Environment must be one of: dev, staging, prod."
  }
}

variable "location" {
  type        = string
  description = "Azure region where resources will be deployed."
  default     = "centralindia"
}

variable "acr_name_suffix" {
  type        = string
  description = "Globally unique alphanumeric suffix for ACR (e.g. your initials + numbers)."
  default     = "rk2026"
}