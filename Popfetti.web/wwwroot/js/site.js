/**
 * Popfetti Online Shopping - Main Frontend Interaction Script
 * Deeply Integrated with jQuery (v3.x) & Bootstrap 5 (Bundle)
 */
$(function () {
    'use strict';

    // =========================================================================
    // 1. Bootstrap 5 Components Initialization via jQuery
    // =========================================================================
    // Initialize all Bootstrap Tooltips
    $('[data-bs-toggle="tooltip"]').each(function () {
        new bootstrap.Tooltip(this);
    });

    // Initialize Bootstrap 5 Toast Component
    var cartToastEl = document.getElementById('cartActionToast');
    var cartToast = cartToastEl ? new bootstrap.Toast(cartToastEl, { delay: 3500 }) : null;

    function showCartToast(title, price, qty) {
        if (!cartToast) return;
        var msg = (qty > 1 ? qty + 'x ' : '') + title + ' (£' + price + ') added to crate.';
        $('#cartToastMessage').text(msg);
        cartToast.show();
    }

    // =========================================================================
    // 2. jQuery Sticky Glassmorphism Navbar Scroll Transition
    // =========================================================================
    var $siteHeader = $('#siteHeader');
    if ($siteHeader.length > 0) {
        var onScrollHeader = function () {
            if ($(window).scrollTop() > 24) {
                $siteHeader.addClass('is-scrolled');
            } else {
                $siteHeader.removeClass('is-scrolled');
            }
        };
        $(window).on('scroll', onScrollHeader);
        onScrollHeader();
    }

    // =========================================================================
    // 3. jQuery Search Overlay Bar with Smooth Transitions & Keyboard Shortcuts
    // =========================================================================
    var $searchBar = $('#searchOverlayBar');
    var $searchInput = $('#searchOverlayInput');

    $('#openSearchBtn').on('click', function (e) {
        e.preventDefault();
        $searchBar.addClass('is-open');
        setTimeout(function () {
            $searchInput.trigger('focus');
        }, 120);
    });

    $('#closeSearchBtn').on('click', function (e) {
        e.preventDefault();
        $searchBar.removeClass('is-open');
    });

    $(document).on('keydown', function (e) {
        if (e.key === 'Escape' && $searchBar.hasClass('is-open')) {
            $searchBar.removeClass('is-open');
        }
    });

    // =========================================================================
    // 4. jQuery Vinyl Essentials Carousel & Progress Bar
    // =========================================================================
    var $track = $('#essentialsTrack');
    var $progressFill = $('#essentialsProgressFill');

    if ($track.length > 0) {
        var updateProgress = function () {
            var trackEl = $track[0];
            var maxScroll = trackEl.scrollWidth - trackEl.clientWidth;
            if (maxScroll <= 0) {
                $progressFill.css('width', '100%');
                return;
            }
            var pct = Math.max(15, Math.min(100, (trackEl.scrollLeft / maxScroll) * 85 + 15));
            $progressFill.css('width', pct + '%');
        };

        $('#essentialsPrevBtn').on('click', function () {
            var scrollAmount = $track.width() * 0.75;
            $track.animate({ scrollLeft: $track.scrollLeft() - scrollAmount }, 300);
        });

        $('#essentialsNextBtn').on('click', function () {
            var scrollAmount = $track.width() * 0.75;
            $track.animate({ scrollLeft: $track.scrollLeft() + scrollAmount }, 300);
        });

        $track.on('scroll', updateProgress);
        updateProgress();
    }

    // =========================================================================
    // 5. jQuery Product Detail Page Gallery Thumbnail Switcher & Quantity Stepper
    // =========================================================================
    var $mainDetailImg = $('#detailMainImage');
    $('.detail-thumb-btn').on('click', function () {
        var $btn = $(this);
        var newSrc = $btn.data('full-src');
        if (newSrc && $mainDetailImg.length > 0) {
            $('.detail-thumb-btn').removeClass('is-active');
            $btn.addClass('is-active');
            // Smooth fade transition using jQuery
            $mainDetailImg.stop(true, true).fadeTo(120, 0.4, function () {
                $mainDetailImg.attr('src', newSrc).fadeTo(150, 1.0);
            });
        }
    });

    var $qtyInput = $('#detailQtyInput');
    if ($qtyInput.length > 0) {
        var maxStock = parseInt($qtyInput.attr('max') || '99', 10);
        $('#detailQtyMinus').on('click', function () {
            var current = parseInt($qtyInput.val() || '1', 10);
            if (current > 1) {
                $qtyInput.val(current - 1);
            }
        });
        $('#detailQtyPlus').on('click', function () {
            var current = parseInt($qtyInput.val() || '1', 10);
            if (current < maxStock) {
                $qtyInput.val(current + 1);
            }
        });
    }

    // =========================================================================
    // 6. jQuery Collection Page Filter Sidebar Accordion Collapse
    // =========================================================================
    $('.filter-block__header').css('cursor', 'pointer').on('click', function () {
        var $header = $(this);
        var $body = $header.next('.filter-block__body');
        $body.stop(true, true).slideToggle(200);
        $header.toggleClass('is-collapsed');
    });

    // =========================================================================
    // =========================================================================
    // 7. User-Isolated Persistent Shopping Cart & Slide-Out Drawer with Selective Checkout & Custom Remove Confirmation
    // =========================================================================
    var $cartBadge = $('#cartBadgeCount');
    var $cartBackdrop = $('#cartDrawerBackdrop');
    var $cartPanel = $('#cartDrawerPanel');
    var $cartItems = $('#cartDrawerItems');
    var $cartSubtotal = $('#cartDrawerSubtotal');
    var $cartSelectAllBar = $('#cartSelectAllBar');
    var $cartSelectAllCheckbox = $('#cartSelectAllCheckbox');
    var $cartSelectAllLabel = $('#cartSelectAllLabel');
    var $cartSelectedSummary = $('#cartSelectedSummary');
    var $cartCheckoutBtn = $('#cartDrawerCheckoutBtn');

    var currentCartItems = [];
    var selectedCartIds = new Set();
    var hasUserManuallyChangedSelection = false;

    function openCartDrawer() {
        $cartBackdrop.stop(true, true).fadeIn(200);
        $cartPanel.css('transform', 'translateX(0)');
    }

    function closeCartDrawer() {
        $cartBackdrop.stop(true, true).fadeOut(200);
        $cartPanel.css('transform', 'translateX(100%)');
    }

    $('#openCartDrawerBtn').on('click', function (e) {
        e.preventDefault();
        fetchCart();
        openCartDrawer();
    });

    $('#closeCartDrawerBtn, #cartDrawerBackdrop').on('click', function () {
        closeCartDrawer();
    });

    function updateCartSelectedUI() {
        var totalAvailable = currentCartItems.length;
        var selectedItems = currentCartItems.filter(function (it) {
            return selectedCartIds.has(it.cartId);
        });

        var selectedCount = selectedItems.length;
        var selectedTotalQty = selectedItems.reduce(function (sum, it) {
            return sum + it.count;
        }, 0);

        var selectedSubtotal = selectedItems.reduce(function (sum, it) {
            return sum + (it.price * it.count);
        }, 0);

        // Update Subtotal Text
        if ($cartSubtotal.length > 0) {
            $cartSubtotal.text('£' + selectedSubtotal.toFixed(2));
        }

        // Update Select All Checkbox state
        if ($cartSelectAllCheckbox.length > 0) {
            if (totalAvailable > 0 && selectedCount === totalAvailable) {
                $cartSelectAllCheckbox.prop('checked', true).prop('indeterminate', false);
            } else if (selectedCount === 0) {
                $cartSelectAllCheckbox.prop('checked', false).prop('indeterminate', false);
            } else {
                $cartSelectAllCheckbox.prop('checked', false).prop('indeterminate', true);
            }
        }

        // Update Summary Counter Text
        if ($cartSelectedSummary.length > 0) {
            $cartSelectedSummary.text(selectedCount + ' of ' + totalAvailable + ' selected');
        }

        // Update Checkout Button
        if ($cartCheckoutBtn.length > 0) {
            if (selectedCount === 0) {
                $cartCheckoutBtn.text('Select Pressings to Checkout').addClass('opacity-75');
            } else {
                $cartCheckoutBtn.text('Proceed to Checkout (£' + selectedSubtotal.toFixed(2) + ')').removeClass('opacity-75');
            }
        }
    }

    function renderCartHtml(data) {
        if (!data) return;
        if (data.cart) {
            data = data.cart;
        }
        var items = data.items || [];
        currentCartItems = items;
        var totalQty = data.totalCount || 0;

        if ($cartBadge.length > 0) {
            $cartBadge.text(totalQty);
            $cartBadge.addClass('scale-pulse');
            setTimeout(function () { $cartBadge.removeClass('scale-pulse'); }, 300);
        }

        if ($cartItems.length === 0) return;

        if (!data.isAuth) {
            $cartSelectAllBar.hide();
            $cartItems.html(
                '<div class="text-center py-5">' +
                    '<div class="fw-black fs-5 mb-2 text-dark" style="font-weight:900;">Welcome, Music Lover!</div>' +
                    '<p class="text-muted small mb-4">Sign in to your collector account to access your persistent record crate and checkout.</p>' +
                    '<a href="/Account/Login?returnUrl=' + encodeURIComponent(window.location.pathname) + '" class="btn-mondo-primary">Sign In / Register</a>' +
                '</div>'
            );
            return;
        }

        if (items.length === 0) {
            $cartSelectAllBar.hide();
            selectedCartIds.clear();
            hasUserManuallyChangedSelection = false;
            $cartItems.html(
                '<div class="text-center py-5">' +
                    '<div class="fw-bold fs-5 mb-2 text-dark">Your Record Crate is Empty</div>' +
                    '<p class="text-muted small mb-4">Explore our limited edition soundtracks and colored vinyl pressings.</p>' +
                    '<a href="/Home/Collection?category=all-music" class="btn-mondo-primary">Browse All Music</a>' +
                '</div>'
            );
            updateCartSelectedUI();
            return;
        }

        // Synchronize selected IDs (default select all if new or not manually customized)
        var validCartIds = new Set(items.map(function (it) { return it.cartId; }));
        if (!hasUserManuallyChangedSelection || selectedCartIds.size === 0) {
            selectedCartIds = new Set(items.map(function (it) { return it.cartId; }));
        } else {
            // Keep only IDs that still exist in cart
            var updatedSet = new Set();
            selectedCartIds.forEach(function (id) {
                if (validCartIds.has(id)) updatedSet.add(id);
            });
            selectedCartIds = updatedSet;
            if (selectedCartIds.size === 0) {
                selectedCartIds = new Set(items.map(function (it) { return it.cartId; }));
            }
        }

        $cartSelectAllBar.show();

        var html = items.map(function (item) {
            var isChecked = selectedCartIds.has(item.cartId);
            return (
                '<div class="d-flex gap-3 align-items-center pb-3 mb-3 border-bottom js-cart-row" data-cart-id="' + item.cartId + '">' +
                    '<div class="d-flex align-items-center" style="padding-right:2px;">' +
                        '<input type="checkbox" class="form-check-input m-0 rounded-0 border-dark js-cart-item-check" data-cart-id="' + item.cartId + '" ' + (isChecked ? 'checked' : '') + ' style="width:19px; height:19px; cursor:pointer;" title="Select item for checkout" />' +
                    '</div>' +
                    '<a href="/Home/Details/' + item.vinylId + '" style="width:72px; height:72px; flex-shrink:0; background:#f4f4f4; display:block; border:1px solid #191919;">' +
                        '<img src="' + item.imageUrl + '" alt="' + item.title + '" style="width:100%; height:100%; object-fit:cover;" />' +
                    '</a>' +
                    '<div class="flex-grow-1">' +
                        '<a href="/Home/Details/' + item.vinylId + '" class="fw-bold d-block text-dark text-decoration-none" style="font-size:0.88rem; line-height:1.3;">' + item.title + '</a>' +
                        '<div class="small text-muted mt-1" style="font-size:11px;">Seller: <b class="text-dark">' + item.sellerName + '</b> &bull; Origin: ' + item.originLocation + '</div>' +
                        '<div class="fw-black mt-1" style="color:var(--mondo-red, #d63021); font-weight:800; font-size:0.9rem;">' + item.formattedSubtotal + ' <span class="text-muted small fw-normal">(' + item.formattedPrice + ' each)</span></div>' +
                        '<div class="d-flex align-items-center gap-2 mt-2">' +
                            '<button type="button" class="btn btn-sm btn-outline-dark py-0 px-2 js-cart-dec" data-cart-id="' + item.cartId + '">-</button>' +
                            '<span class="small fw-bold px-1">' + item.count + '</span>' +
                            '<button type="button" class="btn btn-sm btn-outline-dark py-0 px-2 js-cart-inc" data-cart-id="' + item.cartId + '" ' + (item.count >= item.stock ? 'disabled' : '') + '>+</button>' +
                            '<button type="button" class="btn btn-sm text-danger ms-auto p-0 small text-decoration-underline js-cart-rm" data-cart-id="' + item.cartId + '">Remove</button>' +
                        '</div>' +
                    '</div>' +
                '</div>'
            );
        }).join('');

        $cartItems.html(html);
        updateCartSelectedUI();
    }

    function fetchCart() {
        $.ajax({
            url: '/Cart/GetCart',
            type: 'GET',
            dataType: 'json',
            success: function (data) {
                renderCartHtml(data);
            },
            error: function () {
                console.warn('Could not load cart from server');
            }
        });
    }

    // Checkbox change handlers
    $(document).on('change', '.js-cart-item-check', function () {
        var cartId = $(this).data('cart-id');
        hasUserManuallyChangedSelection = true;
        if ($(this).is(':checked')) {
            selectedCartIds.add(cartId);
        } else {
            selectedCartIds.delete(cartId);
        }
        updateCartSelectedUI();
    });

    $cartSelectAllCheckbox.on('change', function () {
        var checkAll = $(this).is(':checked');
        hasUserManuallyChangedSelection = true;
        if (checkAll) {
            currentCartItems.forEach(function (it) {
                selectedCartIds.add(it.cartId);
            });
        } else {
            selectedCartIds.clear();
        }
        $('.js-cart-item-check').prop('checked', checkAll);
        updateCartSelectedUI();
    });

    // Cart Steppers Quantity
    $cartItems.on('click', '.js-cart-dec', function () {
        var cartId = $(this).data('cart-id');
        var item = currentCartItems.find(function (it) { return it.cartId === cartId; });
        if (item && item.count <= 1) {
            // Prompt removal confirmation if decremented to 0
            confirmAndRemoveCartItem(cartId, item.title);
            return;
        }

        $.ajax({
            url: '/Cart/UpdateQuantity',
            type: 'POST',
            contentType: 'application/json',
            data: JSON.stringify({ cartId: cartId, delta: -1 }),
            success: function (data) {
                renderCartHtml(data);
            }
        });
    });

    $cartItems.on('click', '.js-cart-inc', function () {
        var cartId = $(this).data('cart-id');
        $.ajax({
            url: '/Cart/UpdateQuantity',
            type: 'POST',
            contentType: 'application/json',
            data: JSON.stringify({ cartId: cartId, delta: 1 }),
            success: function (data) {
                if (data.success) {
                    renderCartHtml(data);
                } else if (data.message) {
                    if (typeof window.showAlertModal === 'function') {
                        window.showAlertModal(data.message, 'Crate Notice', 'bi bi-exclamation-circle text-warning');
                    } else {
                        alert(data.message);
                    }
                }
            }
        });
    });

    // Remove Item with Custom In-Site Confirmation Modal Dialog
    function executeRemoveCartItem(cartId) {
        $.ajax({
            url: '/Cart/RemoveItem',
            type: 'POST',
            contentType: 'application/json',
            data: JSON.stringify({ cartId: cartId }),
            success: function (data) {
                selectedCartIds.delete(cartId);
                renderCartHtml(data);
            }
        });
    }

    function confirmAndRemoveCartItem(cartId, itemTitle) {
        var nameDisplay = itemTitle ? ('"' + itemTitle + '"') : 'this item';
        if (typeof window.showConfirmDialog === 'function') {
            window.showConfirmDialog({
                title: 'Remove Vinyl Pressing',
                message: 'Are you sure you want to remove ' + nameDisplay + ' from your record crate?',
                confirmText: 'Remove',
                confirmClass: 'btn-danger',
                iconClass: 'bi bi-trash3-fill text-danger'
            }).then(function (confirmed) {
                if (confirmed) {
                    executeRemoveCartItem(cartId);
                }
            });
        } else {
            if (confirm('Are you sure you want to remove ' + nameDisplay + ' from your record crate?')) {
                executeRemoveCartItem(cartId);
            }
        }
    }

    $cartItems.on('click', '.js-cart-rm', function (e) {
        e.preventDefault();
        var cartId = $(this).data('cart-id');
        var item = currentCartItems.find(function (it) { return it.cartId === cartId; });
        confirmAndRemoveCartItem(cartId, item ? item.title : null);
    });

    // Quick Add to Cart (Global handler with Bootstrap Toast Feedback)
    $(document).on('click', '.js-quick-add-cart', function (e) {
        e.preventDefault();
        var $btn = $(this);
        var id = parseInt($btn.data('id'), 10);
        var title = $btn.data('title') || 'Exclusive Vinyl Record';
        var price = parseFloat($btn.data('price') || '0');

        var $qtyInputEl = $('#detailQtyInput');
        var addQty = ($btn.data('use-qty-input') && $qtyInputEl.length > 0)
            ? Math.max(1, parseInt($qtyInputEl.val() || '1', 10))
            : 1;

        $.ajax({
            url: '/Cart/AddToCart',
            type: 'POST',
            contentType: 'application/json',
            data: JSON.stringify({ vinylId: id, count: addQty }),
            success: function (res) {
                if (!res.isAuth && res.loginUrl) {
                    // Guest user intercepted
                    if (cartToast) {
                        $('#cartToastMessage').text(res.message || 'Please sign in to add pressings to your crate.');
                        cartToast.show();
                    }
                    setTimeout(function () {
                        window.location.href = res.loginUrl;
                    }, 400);
                    return;
                }

                if (res.success) {
                    renderCartHtml(res.cart || res);
                    showCartToast(title, price.toFixed(2), addQty);
                    openCartDrawer();
                } else {
                    if (typeof window.showAlertModal === 'function') {
                        window.showAlertModal(res.message || 'Could not add item to crate.', 'Crate Notice', 'bi bi-exclamation-triangle-fill text-warning');
                    } else {
                        alert(res.message || 'Could not add item to crate.');
                    }
                }
            },
            error: function () {
                if (typeof window.showAlertModal === 'function') {
                    window.showAlertModal('An error occurred while updating your record crate.', 'Crate Error', 'bi bi-wifi-off text-danger');
                } else {
                    alert('An error occurred while updating your record crate.');
                }
            }
        });
    });

    // =========================================================================
    // 8. Checkout Confirmation Modal & Order Placement Flow
    // =========================================================================
    var checkoutConfirmModalEl = document.getElementById('checkoutConfirmModal');
    var checkoutConfirmModal = checkoutConfirmModalEl ? new bootstrap.Modal(checkoutConfirmModalEl) : null;

    var paymentModalEl = document.getElementById('paymentSuccessModal');
    var paymentModal = paymentModalEl ? new bootstrap.Modal(paymentModalEl) : null;

    var activeCheckoutData = null;

    function renderCheckoutAddressDisplay(data) {
        var $content = $('#checkoutAddressContent');
        var addresses = data.addresses || [];
        var selectedId = data.selectedAddressId;

        var selected = addresses.find(function (a) { return a.id === selectedId; });
        if (!selected && addresses.length > 0) {
            selected = addresses.find(function (a) { return a.isDefault; }) || addresses[0];
            data.selectedAddressId = selected.id;
        }

        if (selected) {
            $content.html(
                '<div class="d-flex align-items-center gap-2 mb-1">' +
                    '<span class="fw-black text-dark fs-6">' + selected.recipientName + '</span>' +
                    '<span class="text-muted small fw-bold font-monospace">(' + selected.phone + ')</span>' +
                    (selected.isDefault ? '<span class="badge bg-dark rounded-0 px-2 py-0 small text-uppercase" style="font-size:0.65rem;">Default</span>' : '') +
                '</div>' +
                '<div class="small text-muted text-break font-monospace">' + selected.formattedAddress + '</div>'
            );
            $('#btnToggleAddressText').text('Change / Switch ›');
        } else {
            $content.html(
                '<div class="text-danger fw-bold small d-flex align-items-center gap-2">' +
                    '<i class="bi bi-exclamation-triangle-fill fs-5"></i>' +
                    '<span>No shipping address found. Click here to add a delivery destination.</span>' +
                '</div>'
            );
            $('#btnToggleAddressText').text('+ Add Address');
        }

        // Render saved address switcher list
        var $savedList = $('#checkoutSavedAddressesList');
        if (addresses.length === 0) {
            $savedList.html('<div class="text-muted small text-center py-2">No saved addresses on file.</div>');
        } else {
            var html = addresses.map(function (a) {
                var isChecked = (selected && selected.id === a.id);
                return (
                    '<div class="p-2 border border-dark d-flex align-items-center justify-content-between js-addr-choice ' + (isChecked ? 'bg-light border-2' : '') + '" data-id="' + a.id + '" style="cursor:pointer;">' +
                        '<div>' +
                            '<div class="small fw-bold text-dark">' + a.recipientName + ' <span class="text-muted font-monospace">(' + a.phone + ')</span> ' + (a.isDefault ? '<span class="badge bg-dark text-white rounded-0 px-1" style="font-size:0.6rem;">Default</span>' : '') + '</div>' +
                            '<div class="small text-muted font-monospace">' + a.formattedAddress + '</div>' +
                        '</div>' +
                        '<input type="radio" class="form-check-input m-0 rounded-0 border-dark" name="checkoutAddressRadio" value="' + a.id + '" ' + (isChecked ? 'checked' : '') + ' style="cursor:pointer;" />' +
                    '</div>'
                );
            }).join('');
            $savedList.html(html);
        }
    }

    function renderCheckoutItems(items) {
        var $container = $('#checkoutItemsContainer');
        $('#checkoutItemCount').text(items.length);

        if (!items || items.length === 0) {
            $container.html('<div class="text-muted small text-center py-3">No pressings selected.</div>');
            return;
        }

        var html = items.map(function (it) {
            return (
                '<div class="d-flex align-items-center gap-3 pb-2 border-bottom">' +
                    '<img src="' + it.imageUrl + '" alt="' + it.title + '" class="border border-dark object-fit-cover flex-shrink-0" style="width:58px; height:58px;" />' +
                    '<div class="flex-grow-1 min-w-0">' +
                        '<div class="fw-bold text-dark text-truncate" style="font-size:0.9rem;" title="' + it.title + '">' + it.title + '</div>' +
                        '<div class="small text-muted font-monospace">Qty: <b>' + it.count + '</b> &bull; Unit: ' + it.formattedPrice + '</div>' +
                        '<div class="small text-muted" style="font-size:11px;">Seller: ' + it.sellerName + '</div>' +
                    '</div>' +
                    '<div class="text-end flex-shrink-0">' +
                        '<div class="fw-black font-monospace fs-6" style="color:var(--mondo-red, #d63021); font-weight:800;">' + it.formattedSubtotal + '</div>' +
                    '</div>' +
                '</div>'
            );
        }).join('');

        $container.html(html);
    }

    // Toggle Address Selector Box
    $('#checkoutSelectedAddressCard, #btnToggleAddressList').on('click', function (e) {
        e.preventDefault();
        var $box = $('#checkoutAddressSelectorBox');
        if ($box.hasClass('d-none')) {
            $box.removeClass('d-none');
            if (activeCheckoutData && (!activeCheckoutData.addresses || activeCheckoutData.addresses.length === 0)) {
                $('#checkoutInlineAddressForm').removeClass('d-none');
            }
        } else {
            $box.addClass('d-none');
        }
    });

    // Select address from list
    $(document).on('click', '.js-addr-choice', function () {
        var id = parseInt($(this).data('id'), 10);
        if (activeCheckoutData) {
            activeCheckoutData.selectedAddressId = id;
            renderCheckoutAddressDisplay(activeCheckoutData);
            $('#checkoutAddressSelectorBox').addClass('d-none');
        }
    });

    // Toggle Inline Add Address form
    $('#btnShowAddAddressForm').on('click', function () {
        $('#checkoutInlineAddressForm').removeClass('d-none');
        $('#qaRecipientName').trigger('focus');
    });

    $('#btnCancelQuickAddress').on('click', function () {
        $('#checkoutInlineAddressForm').addClass('d-none');
    });

    // Submit Quick Add Address Form inside Modal
    $('#quickAddressForm').on('submit', function (e) {
        e.preventDefault();
        var form = this;
        if (!form.checkValidity()) {
            form.classList.add('was-validated');
            return;
        }

        var $btn = $('#btnSaveQuickAddress');
        $btn.prop('disabled', true).text('Saving...');

        var payload = {
            recipientName: $('#qaRecipientName').val().trim(),
            phone: $('#qaPhone').val().trim(),
            addressLine1: $('#qaAddress1').val().trim(),
            city: $('#qaCity').val().trim(),
            postalCode: $('#qaPostalCode').val().trim()
        };

        $.ajax({
            url: '/Cart/QuickAddAddress',
            type: 'POST',
            contentType: 'application/json',
            data: JSON.stringify(payload),
            success: function (res) {
                $btn.prop('disabled', false).text('Save & Use Address');
                if (res.success) {
                    if (activeCheckoutData) {
                        activeCheckoutData.addresses = res.addresses;
                        activeCheckoutData.selectedAddressId = res.selectedAddressId;
                        renderCheckoutAddressDisplay(activeCheckoutData);
                    }
                    $('#checkoutInlineAddressForm').addClass('d-none');
                    $('#checkoutAddressSelectorBox').addClass('d-none');
                    form.reset();
                    form.classList.remove('was-validated');
                } else {
                    alert(res.message || 'Could not save address.');
                }
            },
            error: function () {
                $btn.prop('disabled', false).text('Save & Use Address');
                alert('A network error occurred while saving address.');
            }
        });
    });

    // Click "Proceed to Checkout" in Cart Drawer
    $('#cartDrawerCheckoutBtn').on('click', function (e) {
        e.preventDefault();
        var $btn = $(this);
        var isAuth = $btn.attr('data-is-auth') === 'true';
        var loginUrl = $btn.attr('data-login-url') || ('/Account/Login?returnUrl=' + encodeURIComponent(window.location.pathname));

        if (!isAuth) {
            if (cartToast) {
                $('#cartToastMessage').text('Please sign in to proceed with checkout.');
                cartToast.show();
            }
            setTimeout(function () {
                window.location.href = loginUrl;
            }, 350);
            return false;
        }

        var selectedIds = Array.from(selectedCartIds);
        if (selectedIds.length === 0) {
            if (typeof window.showAlertModal === 'function') {
                window.showAlertModal('Please select at least one vinyl pressing from your crate to proceed to checkout.', 'Selection Required', 'bi bi-check2-square text-warning');
            } else {
                alert('Please select at least one vinyl pressing from your crate to proceed to checkout.');
            }
            return false;
        }

        $btn.addClass('disabled').text('Loading Checkout...');

        // Fetch Checkout Preview
        $.ajax({
            url: '/Cart/GetCheckoutPreview',
            type: 'POST',
            contentType: 'application/json',
            data: JSON.stringify({ selectedCartIds: selectedIds }),
            success: function (data) {
                $btn.removeClass('disabled').text('Proceed to Checkout');

                if (!data.isAuth) {
                    window.location.href = '/Account/Login?returnUrl=' + encodeURIComponent(window.location.pathname);
                    return;
                }

                if (!data.success) {
                    if (typeof window.showAlertModal === 'function') {
                        window.showAlertModal(data.message || 'Unable to prepare checkout.', 'Checkout Notice', 'bi bi-exclamation-triangle-fill text-danger');
                    } else {
                        alert(data.message || 'Unable to prepare checkout.');
                    }
                    return;
                }

                activeCheckoutData = data;
                activeCheckoutData.selectedCartIds = selectedIds;

                // Populate Modal Content
                renderCheckoutAddressDisplay(activeCheckoutData);
                renderCheckoutItems(activeCheckoutData.items || []);

                $('#checkoutSubtotalText').text(data.formattedSubtotal || '£0.00');
                $('#checkoutShippingFeeText').text('+ ' + (data.formattedShippingFee || '£0.00'));
                $('#checkoutTotalAmountText').text(data.formattedTotalAmount || '£0.00');
                $('#btnPayNowAmount').text(data.formattedTotalAmount || '£0.00');

                // Close Drawer & Open Checkout Confirmation Modal
                closeCartDrawer();
                if (checkoutConfirmModal) {
                    checkoutConfirmModal.show();
                }
            },
            error: function () {
                $btn.removeClass('disabled').text('Proceed to Checkout');
                if (typeof window.showAlertModal === 'function') {
                    window.showAlertModal('A server error occurred while preparing your checkout.', 'Server Error', 'bi bi-wifi-off text-danger');
                } else {
                    alert('A server error occurred while preparing your checkout.');
                }
            }
        });
    });

    // Execute Order Placement (payNow = true or false)
    function executePlaceOrder(payNow) {
        if (!activeCheckoutData) return;

        if (!activeCheckoutData.selectedAddressId) {
            // Require address
            $('#checkoutAddressSelectorBox').removeClass('d-none');
            $('#checkoutInlineAddressForm').removeClass('d-none');
            $('#qaRecipientName').trigger('focus');
            if (typeof window.showAlertModal === 'function') {
                window.showAlertModal('Please provide a delivery address before placing your order.', 'Address Required', 'bi bi-geo-alt-fill text-warning');
            } else {
                alert('Please provide a delivery address before placing your order.');
            }
            return;
        }

        var $payBtn = $('#btnCheckoutPayNow');
        var $cancelBtn = $('#btnCheckoutCancelPayLater');
        var originalPayText = $payBtn.html();
        var originalCancelText = $cancelBtn.html();

        $payBtn.prop('disabled', true);
        $cancelBtn.prop('disabled', true);

        if (payNow) {
            $payBtn.html('<span class="spinner-border spinner-border-sm me-2"></span>Processing Payment...');
        } else {
            $cancelBtn.html('<span class="spinner-border spinner-border-sm me-2"></span>Saving Order...');
        }

        var payload = {
            selectedCartIds: activeCheckoutData.selectedCartIds,
            addressId: activeCheckoutData.selectedAddressId,
            shippingFee: activeCheckoutData.shippingFee,
            payNow: payNow
        };

        $.ajax({
            url: '/Cart/PlaceOrder',
            type: 'POST',
            contentType: 'application/json',
            data: JSON.stringify(payload),
            success: function (res) {
                $payBtn.prop('disabled', false).html(originalPayText);
                $cancelBtn.prop('disabled', false).html(originalCancelText);

                if (checkoutConfirmModal) {
                    checkoutConfirmModal.hide();
                }

                if (res.success) {
                    // Remove purchased items from selected set and refresh crate
                    (activeCheckoutData.selectedCartIds || []).forEach(function (id) {
                        selectedCartIds.delete(id);
                    });
                    fetchCart();

                    if (payNow) {
                        // Payment Successful Modal
                        $('#paymentSuccessTotal').text(res.totalPaid || '£0.00');
                        if (paymentModal) {
                            paymentModal.show();
                        }
                    } else {
                        // Order entered Pending Payment (1-Minute Countdown) - do not redirect away
                        if (typeof window.showAlertModal === 'function') {
                            window.showAlertModal(
                                'Order saved to Pending Payment. You have a 1-minute window to complete payment in My Orders.',
                                'Order Reserved',
                                'bi bi-clock-history text-warning',
                                2500
                            );
                        } else {
                            alert('Order saved to Pending Payment. You have a 1-minute window to complete payment in My Orders.');
                        }
                    }
                } else {
                    if (typeof window.showAlertModal === 'function') {
                        window.showAlertModal(res.message || 'Order could not be processed.', 'Checkout Notice', 'bi bi-exclamation-triangle-fill text-danger');
                    } else {
                        alert(res.message || 'Order could not be processed.');
                    }
                }
            },
            error: function () {
                $payBtn.prop('disabled', false).html(originalPayText);
                $cancelBtn.prop('disabled', false).html(originalCancelText);
                if (typeof window.showAlertModal === 'function') {
                    window.showAlertModal('An unexpected error occurred during order processing.', 'Network Error', 'bi bi-wifi-off text-danger');
                } else {
                    alert('An unexpected error occurred during order processing.');
                }
            }
        });
    }

    // "Pay Now" Button
    $('#btnCheckoutPayNow').on('click', function () {
        executePlaceOrder(true);
    });

    // "Cancel & Pay Later" Button
    $('#btnCheckoutCancelPayLater').on('click', function () {
        executePlaceOrder(false);
    });

    // Close "X" Button on Modal - Also cancels and puts into Pending Payment as requested
    $('#checkoutModalCloseBtn').on('click', function () {
        if (activeCheckoutData && activeCheckoutData.selectedAddressId) {
            executePlaceOrder(false);
        } else {
            if (checkoutConfirmModal) checkoutConfirmModal.hide();
        }
    });

    // Initial cart sync on page load
    fetchCart();
});


