function levelObject(main) {
	this.main = main;
	this.platform_x = 0.0; 
	this.platform_y = -236.0;
	this.platform_w = 800.0;
	this.platform_h = 128.0; 
}

levelObject.prototype.update = function() {
	//Draw Platform
	graphics.requestDraw(false, 
		 false, 
		 "platform", 
		 this.platform_x, 
		 this.platform_y,
		 this.platform_w, 
		 this.platform_h, 
		 0.0, 
		 this.main.depth_platform, 
		 1.0,
		 1.0,
		 1.0,
		 1.0,
		 0.0, 
		 0.0,
		 1.0,
		 1.0);
}
