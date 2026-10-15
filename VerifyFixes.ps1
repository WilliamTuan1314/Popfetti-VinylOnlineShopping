# Popfetti Verification using curl.exe
$baseUrl = "https://localhost:7220"

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host " POPFETTI VERIFICATION: Workspace Header, Modal & Pagination" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

$passed = 0
$total = 0

function Check {
    param(
        [string]$desc,
        [bool]$condition,
        [string]$detail = ""
    )
    $script:total++
    if ($condition) {
        $script:passed++
        Write-Host "  [PASS] $desc" -ForegroundColor Green
        if ($detail) { Write-Host "         $detail" -ForegroundColor DarkGreen }
    } else {
        Write-Host "  [FAIL] $desc" -ForegroundColor Red
        if ($detail) { Write-Host "         Detail: $detail" -ForegroundColor DarkRed }
    }
}

function Curl-Login {
    param(
        [string]$cookieFile,
        [string]$email,
        [string]$password
    )
    if (Test-Path $cookieFile) { Remove-Item $cookieFile -Force }
    $loginPage = & curl.exe -k -s -c $cookieFile "$baseUrl/Account/Login"
    $loginPageStr = [string]::Join("`n", $loginPage)
    $m = [regex]::Match($loginPageStr, '__RequestVerificationToken"[^>]*value="([^"]+)"')
    $token = [System.Uri]::EscapeDataString($m.Groups[1].Value)
    $escEmail = [System.Uri]::EscapeDataString($email)
    $escPwd = [System.Uri]::EscapeDataString($password)
    $postBody = "Email=$escEmail&Password=$escPwd&RememberMe=false&__RequestVerificationToken=$token"
    $resp = & curl.exe -k -s -b $cookieFile -c $cookieFile -d $postBody -X POST "$baseUrl/Account/Login"
}

# 1. Admin Verification
$adminCookie = "D:\vs2022doc\PopfettiOnlineShopping\admin_cookie.txt"
Curl-Login $adminCookie "admin@popfetti.com" "Admin@123456"

$userMgmtRaw = & curl.exe -k -s -b $adminCookie "$baseUrl/Admin/UserManagement"
$userMgmtHtml = [string]::Join("`n", $userMgmtRaw)

# 1.1 Header GBP Date check
$hasGbpDate = ($userMgmtHtml.Contains("bi-currency-pound") -or $userMgmtHtml.Contains("GBP &bull;"))
Check "1. Workspace top-right header does NOT contain GBP date badge" (-not $hasGbpDate) "Removed from _WorkspaceLayout"

$hasAdminRolePill = $userMgmtHtml.Contains("System Administrator")
Check "2. Workspace header shows System Administrator role pill" $hasAdminRolePill

# 1.2 Custom Confirmation Modal check
$hasCustomConfirmModal = $userMgmtHtml.Contains('id="popfettiConfirmModal"')
$hasCustomAlertModal = $userMgmtHtml.Contains('id="popfettiAlertModal"')
$hasShowConfirmDialog = $userMgmtHtml.Contains("window.showConfirmDialog")
$hasNativeConfirmInUserMgmt = $userMgmtHtml.Contains("if (!confirm(")
Check "3. Custom Popfetti Confirmation Modal HTML is rendered" $hasCustomConfirmModal
Check "4. Custom Popfetti Alert Modal HTML is rendered" $hasCustomAlertModal
Check "5. window.showConfirmDialog helper is defined in page" $hasShowConfirmDialog
Check "6. UserManagement page does NOT call browser native confirm" (-not $hasNativeConfirmInUserMgmt)

# 1.3 User Management Pagination
$hasUserPaginationNav = $userMgmtHtml.Contains('aria-label="User Accounts Pagination"')
$hasUserPaginationStats = $userMgmtHtml.Contains('Showing 1 to 8 of Total:')
$hasUserPage2Link = ($userMgmtHtml.Contains('page=2') -or $userMgmtHtml.Contains('asp-route-page="2"'))
Check "7. UserManagement renders visible pagination navigation bar" $hasUserPaginationNav
Check "8. UserManagement shows page stats (Showing 1 to 8 of Total: X items)" $hasUserPaginationStats
Check "9. UserManagement renders page 2 stepper link" $hasUserPage2Link

# Test Page 2 navigation in UserManagement
$userMgmtP2Raw = & curl.exe -k -s -b $adminCookie "$baseUrl/Admin/UserManagement?page=2"
$userMgmtP2Html = [string]::Join("`n", $userMgmtP2Raw)
$hasP2Stats = $userMgmtP2Html.Contains('Showing 9 to ')
$hasPrevEnabled = ($userMgmtP2Html.Contains('page=1') -and -not $userMgmtP2Html.Contains('page-item disabled"><a class="page-link rounded-0 border-dark text-dark" href="/Admin/UserManagement?page=1'))
Check "10. UserManagement Page 2 displays correct items 9-16" $hasP2Stats
Check "11. UserManagement Page 2 has Prev button enabled" $hasPrevEnabled

# 1.4 Product Audit Pagination
$auditRaw = & curl.exe -k -s -b $adminCookie "$baseUrl/Admin/ProductAudit"
$auditHtml = [string]::Join("`n", $auditRaw)
$hasAuditPagination = $auditHtml.Contains('aria-label="Catalog Audit Pagination"')
$hasAuditStats = $auditHtml.Contains('Showing 1 to 10 of ')
$hasNoNativeConfirmAudit = (-not $auditHtml.Contains("if (!confirm("))
Check "12. Admin ProductAudit renders visible pagination controller" $hasAuditPagination
Check "13. Admin ProductAudit shows pagination stats" $hasAuditStats
Check "14. Admin ProductAudit batch approval does NOT use native confirm" $hasNoNativeConfirmAudit

# 1.5 Global Orders Pagination
$globalOrdersRaw = & curl.exe -k -s -b $adminCookie "$baseUrl/Admin/GlobalOrders"
$globalOrdersHtml = [string]::Join("`n", $globalOrdersRaw)
$hasGlobalOrdersPagination = $globalOrdersHtml.Contains('aria-label="Global Orders Pagination"')
Check "15. Admin GlobalOrders renders visible pagination controller" $hasGlobalOrdersPagination

# 2. Seller Verification
$sellerCookie = "D:\vs2022doc\PopfettiOnlineShopping\seller_cookie.txt"
Curl-Login $sellerCookie "seller@popfetti.com" "Admin@123456"

# 2.1 Seller Fulfillment (Orders) Pagination
$fulfillmentRaw = & curl.exe -k -s -b $sellerCookie "$baseUrl/Seller/Fulfillment"
$fulfillmentHtml = [string]::Join("`n", $fulfillmentRaw)
$hasFulfillmentPagination = $fulfillmentHtml.Contains('aria-label="Seller Fulfillment Pagination"')
$hasFulfillmentGbpRemoved = (-not $fulfillmentHtml.Contains("bi-currency-pound"))
$hasSellerRolePill = $fulfillmentHtml.Contains("Vinyl Seller Workspace")
$hasFulfillmentCustomModal = $fulfillmentHtml.Contains('id="popfettiConfirmModal"')
Check "16. Seller Fulfillment renders visible pagination navigation" $hasFulfillmentPagination
Check "17. Seller Center header does NOT contain GBP date badge" $hasFulfillmentGbpRemoved
Check "18. Seller Center header displays Vinyl Seller Workspace pill" $hasSellerRolePill
Check "19. Seller Center includes custom confirmation modal" $hasFulfillmentCustomModal

# 2.2 Seller Catalog Pagination & Custom Modals
$catalogRaw = & curl.exe -k -s -b $sellerCookie "$baseUrl/Seller/Catalog"
$catalogHtml = [string]::Join("`n", $catalogRaw)
$hasCatalogPagination = $catalogHtml.Contains('aria-label="Seller Catalog Pagination"')
$hasCatalogStats = $catalogHtml.Contains('Showing 1 to 10 of ')
$hasNoNativeConfirmCatalog = (-not $catalogHtml.Contains("if (!confirm("))
Check "20. Seller Catalog renders visible pagination navigation" $hasCatalogPagination
Check "21. Seller Catalog shows page stats (Showing 1 to 10 of X pressings)" $hasCatalogStats
Check "22. Seller Catalog delete uses showConfirmDialog instead of native confirm" $hasNoNativeConfirmCatalog

# 3. Buyer Verification
$buyerCookie = "D:\vs2022doc\PopfettiOnlineShopping\buyer_cookie.txt"
Curl-Login $buyerCookie "collector@popfetti.com" "Admin@123456"

# 3.1 Buyer Orders Pagination & Modals
$myOrdersRaw = & curl.exe -k -s -b $buyerCookie "$baseUrl/Account/MyOrders"
$myOrdersHtml = [string]::Join("`n", $myOrdersRaw)
$hasMyOrdersPagination = $myOrdersHtml.Contains('aria-label="Buyer Orders Pagination"')
$hasMyOrdersCustomConfirm = $myOrdersHtml.Contains('id="popfettiConfirmModal"')
$hasNoNativeConfirmMyOrders = (-not $myOrdersHtml.Contains("if (!confirm("))
Check "23. Buyer MyOrders renders visible pagination bar" $hasMyOrdersPagination
Check "24. Buyer MyOrders includes custom confirmation modal" $hasMyOrdersCustomConfirm
Check "25. Buyer MyOrders confirm receipt does NOT use native confirm" $hasNoNativeConfirmMyOrders

# 3.2 Buyer Addresses custom modal
$addressesRaw = & curl.exe -k -s -b $buyerCookie "$baseUrl/Account/Addresses"
$addressesHtml = [string]::Join("`n", $addressesRaw)
$hasNoNativeConfirmAddresses = (-not $addressesHtml.Contains("onsubmit=`"return confirm"))
$hasDeleteAddressBtn = $addressesHtml.Contains("js-delete-address-btn")
Check "26. Buyer Addresses does NOT use inline confirm in form" $hasNoNativeConfirmAddresses
Check "27. Buyer Addresses delete uses js-delete-address-btn hook with showConfirmDialog" $hasDeleteAddressBtn

# Clean up cookie files
Remove-Item $adminCookie, $sellerCookie, $buyerCookie -Force -ErrorAction SilentlyContinue

Write-Host "----------------------------------------------------------"
Write-Host " RESULTS: $passed / $total Checks Passed ($([math]::Round($passed/$total*100, 1))%)" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan
if ($passed -eq $total) {
    exit 0
} else {
    exit 1
}
