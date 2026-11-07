function skyObject(main) {
	this.main = main;

	this.sky_y = 200.0;

	this.sky_w = 1200.0;
	this.sky_h = 600.0;

	this.sky_x_0 = 0.0;
	this.sky_x_1 = 1200.0;
}

skyObject.prototype.update = function() {

	this.sky_x_0 -= frameTimer.seconds * this.main.sky_scroll_speed;
	this.sky_x_1 -= frameTimer.seconds * this.main.sky_scroll_speed;
	if(this.sky_x_0 < -400 -(0.5 * this.sky_w)) {
		this.sky_x_0 += (2.0 * this.sky_w);
	}

	if(this.sky_x_1 < -400.0 -(0.5 * this.sky_w)) {
		this.sky_x_1 += (2.0 * this.sky_w);
	}

	//Keep em locked
	if(this.sky_x_0 < this.sky_x_1) {
		this.sky_x_1 = this.sky_x_0 + this.sky_w;
	}

	
	//Sky is made up of two repeating pieces
	graphics.requestDraw(false, 
		 false, 
		 "sky", 
		 this.sky_x_0, 
		 this.sky_y,
		 this.sky_w, 
		 this.sky_h, 
		 0.0, 
		 this.main.depth_sky, 
		 1.0,
		 1.0,
		 1.0,
		 1.0,
		 0.0, 
		 0.0,
		 1.0,
		 1.0);

	graphics.requestDraw(false, 
		 false, 
		 "sky", 
		 this.sky_x_1, 
		 this.sky_y,
		 this.sky_w, 
		 this.sky_h, 
		 0.0, 
		 this.main.depth_sky, 
		 1.0,
		 1.0,
		 1.0,
		 1.0,
		 0.0, 
		 0.0,
		 1.0,
		 1.0);
}
