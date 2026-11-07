/*
frameTimer.js :: Alex Paterson, 2014
* Simple frame timer to calculate FPS
*/

function frameTimerObject() {
	this.lastTime;
	this.currentTime;
	this.rawDelta;
	this.seconds;
	
	this.FPSUpdate_Period = 1.0;
	this.FPSUpdate_FrameCount = 0;
	this.FPSUpdate_TimeCount = 0;
	this.FPS = 0.0;
 	this.max_frame_time = 100; //10 FPS is slowest...
}

frameTimerObject.prototype.update = function() { 
	if(this.lastTime == undefined) { 
		this.lastTime = Date.now();
	}
	
	this.currentTime = Date.now();
	this.rawDelta = this.currentTime - this.lastTime;
	if(this.rawDelta > this.max_frame_time) {
		this.rawDelta = this.max_frame_time;
	}
	if(this.rawDelta == 0.0) { 
		this.seconds = 0.0;
	}
	else { 
		this.seconds = this.rawDelta * 0.001;
	}
	
	this.lastTime = this.currentTime;
	
	this.FPSUpdate_TimeCount += this.seconds;
	this.FPSUpdate_FrameCount++;
	if(this.FPSUpdate_TimeCount > this.FPSUpdate_Period) { 
		this.FPS = this.FPSUpdate_FrameCount / this.FPSUpdate_TimeCount;
		this.FPSUpdate_TimeCount = 0.0;
		this.FPSUpdate_FrameCount = 0;
		//console.log("FPS: " + this.FPS);
	}
}
