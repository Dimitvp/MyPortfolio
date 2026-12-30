/*-----------------------------------------------------------------------------------
/*
/* Init JS
/*
-----------------------------------------------------------------------------------*/

 jQuery(document).ready(function($) {

/*----------------------------------------------------*/
/* FitText Settings
------------------------------------------------------ */

    setTimeout(function() {
	   $('h1.responsive-headline').fitText(1, { minFontSize: '40px', maxFontSize: '90px' });
	 }, 100);


/*----------------------------------------------------*/
/* Smooth Scrolling
------------------------------------------------------ */

   $('.smoothscroll').on('click',function (e) {
	    e.preventDefault();

	    var target = this.hash,
	    $target = $(target);

	    $('html, body').stop().animate({
	        'scrollTop': $target.offset().top
	    }, 800, 'swing', function () {
	        window.location.hash = target;
	    });
	});


/*----------------------------------------------------*/
/* Highlight the current section in the navigation bar
------------------------------------------------------*/

	var navigation_links = $("#nav-wrap a");

	// The current section is the one that crosses a line 35% below the top of the window.
	var section_observer = new IntersectionObserver(function(entries) {

		entries.filter(function(entry) { return entry.isIntersecting; }).forEach(function(entry) {

			navigation_links.parent().removeClass("current");
			$('#nav-wrap a[href="#' + entry.target.id + '"]').parent().addClass("current");

		});

	}, { rootMargin: '-35% 0px -65% 0px' });

	$("#home, section").each(function() {
		section_observer.observe(this);
	});


/*----------------------------------------------------*/
/*	Make sure that #header-background-image height is
/* equal to the browser height.
------------------------------------------------------ */

   $('header').css({ 'height': $(window).height() });
   $(window).on('resize', function() {

        $('header').css({ 'height': $(window).height() });
        $('body').css({ 'width': $(window).width() })
   });


/*----------------------------------------------------*/
/*	Fade In/Out Primary Navigation
------------------------------------------------------*/

   $(window).on('scroll', function() {

		var h = $('header').height();
		var y = $(window).scrollTop();
      var nav = $('#nav-wrap');

	   if ( (y > h*.20) && (y < h) && ($(window).outerWidth() > 768 ) ) {
	      nav.fadeOut('fast');
	   }
      else {
         if (y < h*.20) {
            nav.removeClass('opaque').fadeIn('fast');
         }
         else {
            nav.addClass('opaque').fadeIn('fast');
         }
      }

	});


/*----------------------------------------------------*/
/*	Modal Popup
------------------------------------------------------*/

    $('.item-wrap a').magnificPopup({

       type:'inline',
       fixedContentPos: false,
       removalDelay: 200,
       showCloseBtn: false,
       mainClass: 'mfp-fade'

    });

    $(document).on('click', '.popup-modal-dismiss', function (e) {
    		e.preventDefault();
    		$.magnificPopup.close();
    });


/*----------------------------------------------------*/
/*	contact form
------------------------------------------------------*/

   $('form#contactForm').on('submit', function(e) {

      e.preventDefault();

      var form = $(this);
      var button = form.find('button.submit');

      button.prop('disabled', true);
      $('#message-warning').hide();
      $('#image-loader').fadeIn();

      $.ajax({
         type: 'POST',
         url: form.attr('action'),
         data: form.serialize()
      })
      .done(function() {
         $('#contactForm').fadeOut();
         $('#message-success').fadeIn();
      })
      .fail(function(xhr) {
         var message = xhr.status === 429
            ? 'Too many messages. Please try again in a few minutes.'
            : (xhr.responseText || 'Your message could not be sent. Please try again later.');
         // text(), not html(): the response must never be rendered as markup.
         $('#message-warning').text(message).fadeIn();
         button.prop('disabled', false);
         // A token works only once, so the next try needs a new one.
         if (window.turnstile) {
            window.turnstile.reset();
         }
      })
      .always(function() {
         $('#image-loader').fadeOut();
      });
   });


});








