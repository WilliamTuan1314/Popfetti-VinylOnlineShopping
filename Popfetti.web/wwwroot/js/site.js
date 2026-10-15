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
    // 7. User-Isolated Persistent Shopping Cart & Slide-Out Drawer
    // =========================================================================
    var $cartBadge = $('#cartBadgeCount');
    var $cartBackdrop = $('#cartDrawerBackdrop');
    var $cartPanel = $('#cartDrawerPanel');
    var $cartItems = $('#cartDrawerItems');
    var $cartSubtotal = $('#cartDrawerSubtotal');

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

    function renderCartHtml(data) {
        var items = data.items || [];
        var totalQty = data.totalCount || 0;
        var subtotal = data.formattedSubtotal || '£0.00';

        if ($cartBadge.length > 0) {
            $cartBadge.text(totalQty);
            $cartBadge.addClass('scale-pulse');
            setTimeout(function () { $cartBadge.removeClass('scale-pulse'); }, 300);
        }

        if ($cartSubtotal.length > 0) {
            $cartSubtotal.text(subtotal);
        }

        if ($cartItems.length === 0) return;

        if (!data.isAuth) {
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
            $cartItems.html(
                '<div class="text-center py-5">' +
                    '<div class="fw-bold fs-5 mb-2 text-dark">Your Record Crate is Empty</div>' +
                    '<p class="text-muted small mb-4">Explore our limited edition soundtracks and colored vinyl pressings.</p>' +
                    '<a href="/Home/Collection?category=all-music" class="btn-mondo-primary">Browse All Music</a>' +
                '</div>'
            );
            return;
        }

        var html = items.map(function (item) {
            return (
                '<div class="d-flex gap-3 align-items-center pb-3 mb-3 border-bottom">' +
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
                            '<button type="button" class="btn btn-sm text-secondary ms-auto p-0 small text-decoration-underline js-cart-rm" data-cart-id="' + item.cartId + '">Remove</button>' +
                        '</div>' +
                    '</div>' +
                '</div>'
            );
        }).join('');

        $cartItems.html(html);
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

    // Cart Steppers & Remove
    $cartItems.on('click', '.js-cart-dec', function () {
        var cartId = $(this).data('cart-id');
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

    $cartItems.on('click', '.js-cart-rm', function () {
        var cartId = $(this).data('cart-id');
        $.ajax({
            url: '/Cart/RemoveItem',
            type: 'POST',
            contentType: 'application/json',
            data: JSON.stringify({ cartId: cartId }),
            success: function (data) {
                renderCartHtml(data);
            }
        });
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
                    renderCartHtml(res);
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
    // 8. Checkout Flow: Address Interception & Direct Payment Execution
    // =========================================================================
    var addressModalEl = document.getElementById('checkoutAddressModal');
    var addressModal = addressModalEl ? new bootstrap.Modal(addressModalEl) : null;

    var paymentModalEl = document.getElementById('paymentSuccessModal');
    var paymentModal = paymentModalEl ? new bootstrap.Modal(paymentModalEl) : null;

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

        // Disable button during checkout request
        $btn.addClass('disabled').text('Processing Checkout...');

        $.ajax({
            url: '/Cart/Checkout',
            type: 'POST',
            contentType: 'application/json',
            success: function (res) {
                $btn.removeClass('disabled').text('Proceed to Checkout');

                if (!res.isAuth && res.loginUrl) {
                    window.location.href = res.loginUrl;
                    return;
                }

                if (res.needsAddress) {
                    // Branch A: Buyer has no address -> Intercept with Add Shipping Address Modal
                    closeCartDrawer();
                    if (addressModal) {
                        addressModal.show();
                    }
                    return;
                }

                if (res.success) {
                    // Branch B: Payment Successful!
                    closeCartDrawer();
                    $('#paymentSuccessTotal').text(res.totalPaid || '£0.00');
                    if (paymentModal) {
                        paymentModal.show();
                    }
                    fetchCart(); // Refreshes crate to empty
                } else {
                    if (typeof window.showAlertModal === 'function') {
                        window.showAlertModal(res.message || 'Payment processing could not be completed.', 'Checkout Notice', 'bi bi-credit-card text-danger');
                    } else {
                        alert(res.message || 'Payment processing could not be completed.');
                    }
                }
            },
            error: function () {
                $btn.removeClass('disabled').text('Proceed to Checkout');
                if (typeof window.showAlertModal === 'function') {
                    window.showAlertModal('A server error occurred during checkout processing.', 'Server Error', 'bi bi-wifi-off text-danger');
                } else {
                    alert('A server error occurred during checkout processing.');
                }
            }
        });
    });

    // Submit Add Address and Complete Payment
    $('#checkoutAddressForm').on('submit', function (e) {
        e.preventDefault();
        var form = this;
        if (!form.checkValidity()) {
            form.classList.add('was-validated');
            return;
        }

        var $saveBtn = $('#saveAndPayBtn');
        $saveBtn.prop('disabled', true).html('<span class="spinner-border spinner-border-sm me-2"></span>Processing Payment...');

        var payload = {
            recipientName: $('#modalRecipientName').val().trim(),
            phone: $('#modalPhone').val().trim(),
            addressLine1: $('#modalAddress1').val().trim(),
            city: $('#modalCity').val().trim(),
            postalCode: $('#modalPostalCode').val().trim()
        };

        $.ajax({
            url: '/Cart/SaveAddressAndCheckout',
            type: 'POST',
            contentType: 'application/json',
            data: JSON.stringify(payload),
            success: function (res) {
                $saveBtn.prop('disabled', false).text('Save & Pay Now');
                if (res.success) {
                    if (addressModal) addressModal.hide();
                    $('#paymentSuccessTotal').text(res.totalPaid || '£0.00');
                    if (paymentModal) paymentModal.show();
                    fetchCart();
                } else {
                    if (typeof window.showAlertModal === 'function') {
                        window.showAlertModal(res.message || 'Failed to save address and process payment.', 'Payment Notice', 'bi bi-geo-alt text-danger');
                    } else {
                        alert(res.message || 'Failed to save address and process payment.');
                    }
                }
            },
            error: function (xhr) {
                $saveBtn.prop('disabled', false).text('Save & Pay Now');
                if (typeof window.showAlertModal === 'function') {
                    window.showAlertModal('Error processing checkout. Please try again.', 'Checkout Error', 'bi bi-wifi-off text-danger');
                } else {
                    alert('Error processing checkout. Please try again.');
                }
            }
        });
    });

    // Initial cart sync on page load
    fetchCart();
});

